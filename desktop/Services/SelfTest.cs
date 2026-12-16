using System.Text.Json;
using UniversalSamsungDebloater.Models;
using UniversalSamsungDebloater.ViewModels;

namespace UniversalSamsungDebloater.Services;

public static class SelfTest
{
    public static int Run()
    {
        try
        {
            var catalog = new CatalogService().Load();
            Assert(catalog.Packages.Count >= 1400, "Catalog contains at least 1,400 packages.");
            Assert(catalog.Packages.Select(item => item.Package).Distinct(StringComparer.Ordinal).Count() == catalog.Packages.Count, "Catalog package names are unique.");
            Assert(catalog.Packages.Count(item => item.Protected) >= 35, "Unsafe/core packages are hard-blocked.");
            Assert(catalog.Packages.Count(item => item.Tags.Contains("AI", StringComparer.Ordinal)) >= 30, "De-AI coverage is present.");
            foreach (var required in new[]
                     {
                         "com.samsung.android.aicore", "com.google.android.aicore", "com.google.android.apps.bard",
                         "com.google.android.gms", "com.google.android.gsf", "com.tmobile.echolocate",
                         "com.att.myWireless", "com.vzw.ecid", "com.facebook.appmanager"
                     })
            {
                Assert(catalog.Packages.Any(item => item.Package == required), $"Required package {required} is present.");
            }

            Assert(ProfilePolicy.Profiles.Count == 6, "Six profiles are available.");
            Assert(catalog.PackageCount == catalog.Packages.Count, "The catalog's package count matches its contents.");
            var catalogIds = catalog.Packages.Select(item => item.Package).ToHashSet(StringComparer.Ordinal);
            var missingConfigured = ProfilePolicy.ConfiguredPackageIds.Where(item => !catalogIds.Contains(item)).ToList();
            Assert(missingConfigured.Count == 0, $"Every curated profile package exists in the catalog: {string.Join(", ", missingConfigured)}");

            var profileSelections = ProfilePolicy.Profiles.ToDictionary(
                profile => profile,
                profile => catalog.Packages.Where(package => ProfilePolicy.Matches(profile, package)).ToList(),
                StringComparer.Ordinal);
            foreach (var (profile, packages) in profileSelections)
            {
                Assert(packages.Count > 0, $"Profile {profile} contains packages.");
                Assert(packages.All(package => !ProfilePolicy.IsCoreProtected(package)), $"Profile {profile} excludes protected core packages.");
            }

            var simple = profileSelections[ProfilePolicy.SimpleDebloat].ToDictionary(item => item.Package, StringComparer.Ordinal);
            foreach (var packageId in new[] { "com.samsung.sree", "com.samsung.android.app.find", "com.samsung.android.bixby.agent",
                         "com.samsung.android.game.gamehome", "com.samsung.android.app.sketchbook", "com.samsung.android.app.spage",
                         "com.samsung.android.app.notes", "com.samsung.android.app.tips", "com.sec.android.app.sbrowser",
                         "com.google.android.apps.youtube.music", "com.samsung.android.tvplus", "com.samsung.android.oneconnect", "com.sec.android.app.shealth",
                         "com.spotify.music", "com.samsung.android.app.watchmanager", "com.sec.android.easyMover",
                         "com.google.android.apps.tachyon", "com.google.android.apps.meetings", "com.google.android.apps.labs.language.tailwind",
                         "com.samsung.android.spay", "com.google.android.apps.walletnfcrel" })
            {
                Assert(simple.ContainsKey(packageId), $"Simple Debloat includes {packageId}.");
                var app = new PackageItemViewModel(simple[packageId]) { State = PackageStates.Enabled };
                Assert(app.CanDisable && !app.CanUninstall, $"{packageId} can be disabled without a system copy.");
                Assert(ProfilePolicy.Matches(ProfilePolicy.SimpleDebloat, app.Catalog, isSystem: false),
                    $"{packageId} matches Simple Debloat when Android classifies it as a regular app.");
                app.IsSystem = true;
                Assert(app.CanDisable && app.CanUninstall, $"{packageId} remains eligible as a system preload.");
            }
            var full = profileSelections[ProfilePolicy.FullDebloat];
            foreach (var isSystem in new[] { true, false })
            {
                foreach (var package in catalog.Packages)
                {
                    var included = ProfilePolicy.Profiles.Any(profile => profile != ProfilePolicy.FullDebloat &&
                        ProfilePolicy.Matches(profile, package, isSystem));
                    Assert(ProfilePolicy.Matches(ProfilePolicy.FullDebloat, package, isSystem) == included,
                        $"Full Debloat exactly combines its component profiles for {package.Package}.");
                }
            }
            foreach (var id in new[] { "com.google.android.gm", "com.google.android.apps.maps", "com.samsung.android.arzone" })
                Assert(simple.ContainsKey(id), $"Simple Debloat includes {id} from the retired optional profiles.");
            var deSamsung = profileSelections[ProfilePolicy.FullDeSamsung];
            Assert(deSamsung.Any(item => item.Package == "com.sec.android.app.samsungapps"), "Full De-Samsung includes Galaxy Store.");
            Assert(deSamsung.Any(item => item.Package == "com.samsung.android.scloud"), "Full De-Samsung includes Samsung Cloud.");
            Assert(deSamsung.All(item => item.Category == "Samsung"), "Full De-Samsung only selects reviewed Samsung packages.");
            var deAi = profileSelections[ProfilePolicy.DeAi].ToDictionary(item => item.Package, StringComparer.Ordinal);
            Assert(deAi.ContainsKey("com.google.android.apps.bard"), "De-AI includes the Gemini app.");
            Assert(ProfilePolicy.Matches(ProfilePolicy.DeAi, deAi["com.google.android.apps.bard"], isSystem: false),
                "De-AI also includes Gemini when installed as a regular app.");
            foreach (var id in new[] { "com.google.android.aicore", "com.google.android.as", "com.google.android.as.oss",
                         "com.samsung.android.aicore", "com.samsung.android.smartsuggestions", "com.samsung.android.offline.languagemodel" })
                Assert(deAi.TryGetValue(id, out var target) && ProfilePolicy.RequiresTypedConfirmation(target),
                    $"De-AI includes {id} behind typed confirmation.");
            Assert(CarrierProfile.RequestedIds.Count() == 87, "All 87 requested carrier IDs are recorded.");
            var byId = catalog.Packages.ToDictionary(item => item.Package, StringComparer.Ordinal);
            foreach (var id in CarrierProfile.RequestedIds)
            {
                Assert(ProfilePolicy.IsCarrierCandidate(id), $"{id} is visible in the carrier review.");
                var package = byId[id];
                Assert(ProfilePolicy.Matches(ProfilePolicy.CarrierDebloat, package) == CarrierProfile.IsRequestedOptional(id),
                    $"{id} follows its reviewed removal status.");
            }
            Assert(full.All(item => !item.Package.Contains("dialer", StringComparison.OrdinalIgnoreCase)), "Full debloat excludes dialers.");
            Assert(full.All(item => !item.Package.Contains("incall", StringComparison.OrdinalIgnoreCase)), "Full debloat excludes in-call components.");
            Assert(full.All(item => !item.Package.Contains("font", StringComparison.OrdinalIgnoreCase)), "Full debloat excludes fonts.");
            Assert(full.All(item => !item.Package.Contains(".telecom", StringComparison.OrdinalIgnoreCase)), "Full debloat excludes telecom stack components.");
            foreach (var packageId in new[] { "com.samsung.android.dialer", "com.samsung.android.app.telephonyui",
                         "com.samsung.android.incallui", "com.samsung.android.incall.contentprovider",
                         "com.monotype.android.font.foundation", "com.monotype.android.font.samsungone",
                         "com.sec.android.app.SecSetupWizard", "com.google.android.webview", "com.google.android.inputmethod.latin",
                         "com.sec.imsservice", "com.samsung.tmowfc.wfccontroller",
                         "com.google.android.apps.safetyhub", "com.att.mobile.android.vvm", "com.samsung.android.fmm",
                         "com.samsung.android.service.stplatform", "com.samsung.android.spayfw",
                         "com.sec.android.easyMover.Agent", "com.samsung.android.scs", "com.android.simappdialog",
                         "com.tmobile.simlock", "com.vzw.apnlib", "com.samsung.vvm", "com.verizon.onetalk.dialer" })
            {
                var candidate = catalog.Packages.Single(package => package.Package == packageId);
                Assert(!ProfilePolicy.CanChange(candidate), $"{packageId} is blocked for disabling and uninstalling.");
                Assert(ProfilePolicy.Profiles.All(profile => !ProfilePolicy.Matches(profile, candidate)), $"{packageId} is absent from every profile.");
            }
            foreach (var id in new[] { "com.google.android.gms", "com.google.android.gsf", "com.android.vending" })
                Assert(ProfilePolicy.Profiles.Where(profile => profile is not ProfilePolicy.FullDeGoogle and not ProfilePolicy.FullDebloat)
                    .All(profile => profileSelections[profile].All(package => package.Package != id)), $"{id} stays in the expert Google-removal presets.");
            var dialer = new PackageItemViewModel(catalog.Packages.Single(package => package.Package == "com.samsung.android.dialer"))
                { IsSystem = true, State = PackageStates.Enabled };
            dialer.IsSelected = true;
            Assert(!dialer.IsSelected && !dialer.CanDisable && !dialer.CanUninstall, "Enabled Samsung Phone cannot be selected or removed.");
            dialer.IsSystem = false;
            dialer.State = PackageStates.Uninstalled;
            dialer.IsSelected = true;
            Assert(dialer.IsSelected && dialer.CanRestore && !dialer.CanDisable, "Previously removed Samsung Phone remains selectable for repair.");
            var spotify = simple["com.spotify.music"];
            Assert(ProfilePolicy.Matches(ProfilePolicy.FullDebloat, spotify, isSystem: false),
                "Full Debloat includes regular Spotify installs through Simple Debloat.");
            var netflix = catalog.Packages.Single(item => item.Package == "com.netflix.mediaclient");
            Assert(!ProfilePolicy.CanDisable(netflix, false) && ProfilePolicy.CanDisable(netflix, true),
                "A regular Netflix install remains outside the allowed list.");
            var deGoogle = profileSelections[ProfilePolicy.FullDeGoogle];
            Assert(deGoogle.Any(item => item.Package == "com.google.android.gms"), "Full De-Google includes Google Play services.");
            Assert(deGoogle.Any(item => item.Package == "com.google.android.gsf"), "Full De-Google includes Google Services Framework.");
            Assert(deGoogle.Any(item => item.Package == "com.android.vending"), "Full De-Google includes Play Store.");
            Assert(deGoogle.All(item => item.Package is not "com.google.android.webview" and not "com.google.android.inputmethod.latin" and not "com.google.android.dialer"),
                "Full De-Google preserves WebView, the default keyboard, and the phone dialer.");

            Assert(AdbService.IsValidPackageName("com.samsung.android.aicore"), "Valid package name passes.");
            Assert(!AdbService.IsValidPackageName("com.test;reboot"), "Package command injection is rejected.");
            Assert(AdbService.IsValidSerial("192.168.1.5:5555"), "Wireless ADB serial passes.");
            Assert(!AdbService.IsValidSerial("serial & whoami"), "Serial command injection is rejected.");
            Assert(AdbService.ParseOneUiVersion("50100") == "5.1", "One UI 5.1 conversion.");
            Assert(AdbService.ParseOneUiVersion("90500") == "9.5", "One UI 9.5 conversion.");

            var inventory = new PackageInventory
            {
                All = new HashSet<string>(["com.example.enabled", "com.example.disabled", "com.example.removed"], StringComparer.Ordinal),
                Installed = new HashSet<string>(["com.example.enabled", "com.example.disabled"], StringComparer.Ordinal),
                Disabled = new HashSet<string>(["com.example.disabled"], StringComparer.Ordinal)
            };
            Assert(inventory.GetState("com.example.enabled") == PackageStates.Enabled, "Enabled state works.");
            Assert(inventory.GetState("com.example.disabled") == PackageStates.Disabled, "Disabled state works.");
            Assert(inventory.GetState("com.example.removed") == PackageStates.Uninstalled, "Removed state works.");
            Assert(inventory.GetState("com.example.absent") == PackageStates.Absent, "Absent state works.");

            Console.WriteLine(JsonSerializer.Serialize(new
            {
                valid = true,
                product = "Universal Samsung Debloater - By: Atlas (dxpectra)",
                version = AppRelease.Version,
                packageCount = catalog.Packages.Count,
                samsung = catalog.Packages.Count(item => item.Category == "Samsung"),
                google = catalog.Packages.Count(item => item.Category == "Google"),
                carrier = catalog.Packages.Count(item => item.Category == "Carrier"),
                ai = catalog.Packages.Count(item => item.Tags.Contains("AI", StringComparer.Ordinal)),
                protectedPackages = catalog.Packages.Count(ProfilePolicy.IsCoreProtected),
                requestedCarrierPackages = CarrierProfile.RequestedIds.Count(),
                requestedCarrierSelectable = CarrierProfile.RequestedIds.Count(CarrierProfile.IsRequestedOptional),
                profiles = profileSelections.ToDictionary(item => item.Key, item => item.Value.Count)
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"SELF-TEST FAILED: {exception}");
            return 1;
        }
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
