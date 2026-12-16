using UniversalSamsungDebloater.Models;

namespace UniversalSamsungDebloater.Services;

public static class ProfilePolicy
{
    public const string SimpleDebloat = "Simple Debloat";
    public const string FullDeSamsung = "Full De-Samsung";
    public const string FullDeGoogle = "Full De-Google";
    public const string DeAi = "De-AI (Samsung + Google)";
    public const string CarrierDebloat = "Carrier Debloat";
    public const string FullDebloat = "Full Debloat (expert)";

    public static IReadOnlyList<string> Profiles { get; } =
    [
        SimpleDebloat,
        CarrierDebloat,
        DeAi,
        FullDeGoogle,
        FullDeSamsung,
        FullDebloat
    ];

    private static readonly HashSet<string> DeGoogleCriticalExceptions = new(StringComparer.Ordinal)
    {
        "com.android.vending",
        "com.google.android.gms",
        "com.google.android.gsf"
    };

    private static readonly HashSet<string> ClutterPackages = new(StringComparer.Ordinal)
    {
        "com.samsung.sree",                              // Samsung Global Goals
        "com.samsung.android.app.tips",
        "com.samsung.android.app.spage",                // Samsung Free
        "com.samsung.android.ipsgeofence",               // Visit In
        "de.axelspringer.yana.zeropage",                 // Upday
        "com.samsung.android.app.headlines",             // Flipboard panel
        "tv.peel.samsung.app",
        "com.hancom.office.viewer",
        "com.dti.samsung",                               // Mobile Services Manager
        "com.aura.oobe.samsung",
        "com.aura.oobe.samsung.gl",
        "com.facebook.services",
        "com.facebook.appmanager",
        "com.facebook.system",
        "com.amazon.appmanager"
    };

    // Exact optional apps eligible for Disable even when installed under /data.
    private static readonly HashSet<string> SimpleApps = new(StringComparer.Ordinal)
    {
        "com.samsung.sree",
        "com.samsung.android.app.find",
        "com.samsung.android.bixby.agent",
        "com.samsung.android.game.gamehome",
        "com.sec.android.game.gamehome",
        "com.samsung.android.app.sketchbook",
        "com.samsung.android.app.spage",
        "com.samsung.android.app.news",
        "com.samsung.android.app.notes",
        "com.samsung.android.app.tips",
        "com.sec.android.app.sbrowser",
        "com.sec.android.app.sbrowser.lite",
        "com.google.android.apps.youtube.music",
        "com.samsung.android.tvplus",
        "com.samsung.android.oneconnect",
        "com.sec.android.app.shealth",
        "com.samsung.android.voc",
        "com.samsung.oh",
        "com.sec.android.app.music"
    };

    private static readonly HashSet<string> SimpleExtraApps = new(StringComparer.Ordinal)
    {
        "com.spotify.music",
        "com.samsung.android.app.watchmanager",
        "com.sec.android.easyMover",
        "com.google.android.apps.tachyon", // Google Meet, formerly Duo
        "com.google.android.apps.meetings", // Older Google Meet app
        "com.google.android.apps.labs.language.tailwind",
        "com.samsung.android.spay",
        "com.google.android.apps.walletnfcrel"
    };

    private static readonly HashSet<string> ThirdPartyPreloadPackages = new(StringComparer.Ordinal)
    {
        "com.facebook.katana",
        "com.netflix.mediaclient",
        "com.spotify.music",
        "com.linkedin.android",
        "com.booking.aidprovider",
        "com.booking",
        "com.amazon.mShop.android.shopping",
        "com.microsoft.appmanager",
        "com.microsoft.skydrive",
        "com.microsoft.office.officehubrow",
        "com.microsoft.office.outlook"
    };

    // Optional Samsung features only. Core phone, One UI, setup, input, radio, and font packages are never inferred.
    private static readonly HashSet<string> SamsungOptionalPackages = new(StringComparer.Ordinal)
    {
        "com.sec.android.app.camera.sticker",
        "com.samsung.android.livestickers",
        "com.samsung.android.emojiupdater",
        "com.samsung.android.aremojieditor",
        "com.samsung.android.aremoji",
        "com.samsung.android.arzone",
        "com.samsung.android.ardrawing",
        "com.samsung.android.visionarapps",
        "com.samsung.android.game.gamehome",
        "com.sec.android.game.gamehome",
        "com.samsung.android.voc",
        "com.samsung.oh",
        "com.sec.android.sidesync30",
        "com.samsung.android.app.social",
        "com.sec.android.app.sns3",
        "com.sec.android.app.tourviewer"
    };

    private static readonly HashSet<string> SamsungAdditionalApps = new(StringComparer.Ordinal)
    {
        "com.hancom.office.editor",
        "com.hancom.office.editor.hidden"
    };

    private static readonly HashSet<string> DeSamsungAdditionalPackages = new(StringComparer.Ordinal)
    {
        "com.sec.android.app.samsungapps",
        "com.samsung.android.themestore",
        "com.samsung.android.scloud",
        "com.samsung.android.rubin.app",
        "com.samsung.android.app.routines",
        "com.samsung.android.app.reminder",
        "com.samsung.android.email.provider",
        "com.sec.android.app.voicenote",
        "com.samsung.android.video",
        "com.samsung.android.calendar"
    };

    // User-facing, non-framework Google extras. Full De-Google remains separate and explicit.
    private static readonly HashSet<string> GoogleOptionalPackages = new(StringComparer.Ordinal)
    {
        "com.google.android.youtube",
        "com.google.android.apps.youtube.music",
        "com.google.android.apps.youtube.vr",
        "com.google.android.apps.youtube.mango",
        "com.google.android.apps.youtube.kids",
        "com.google.android.apps.youtube.gaming",
        "com.google.android.apps.youtube.creator",
        "com.google.android.videos",
        "com.google.android.apps.tachyon",
        "com.google.android.apps.meetings",
        "com.google.android.apps.books",
        "com.google.android.music",
        "com.google.android.play.games",
        "com.google.android.apps.magazines",
        "com.google.android.apps.podcasts",
        "com.google.android.apps.genie.geniewidget",
        "com.google.android.apps.pixel.subzero",
        "com.google.android.apps.privacy.wildlife",
        "com.google.android.apps.subscriptions.red"
    };

    private static readonly HashSet<string> DeGoogleAdditionalPackages = new(StringComparer.Ordinal)
    {
        "com.google.android.gsf.login", // Google account integration, separate from Samsung account and Android setup
        "com.google.android.gms.location.history",
        "com.google.android.syncadapters.calendar",
        "com.google.android.syncadapters.bookmarks",
        "com.google.android.gm",
        "com.google.android.gm.lite",
        "com.google.android.apps.maps",
        "com.google.android.apps.mapslite",
        "com.google.android.apps.photos",
        "com.google.android.apps.docs",
        "com.google.android.keep",
        "com.google.android.apps.chromecast.app",
        "com.google.android.googlequicksearchbox",
        "com.google.android.projection.gearhead",
        "com.android.chrome"
    };

    private static readonly HashSet<string> GoogleEverydayApps = new(StringComparer.Ordinal)
    {
        "com.google.android.gm",
        "com.google.android.apps.maps",
        "com.google.android.apps.photos",
        "com.google.android.apps.docs"
    };

    private static readonly HashSet<string> AiPackages = new(StringComparer.Ordinal)
    {
        "com.google.android.apps.bard",
        "com.google.android.apps.googleassistant",
        "com.google.android.apps.assistant",
        "com.google.android.apps.aiwallpapers",
        "com.google.android.apps.labs.language.tailwind",
        "com.samsung.android.bixby.wakeup",
        "com.samsung.android.bixby.voiceinput",
        "com.samsung.android.bixby.service",
        "com.samsung.android.bixby.agent",
        "com.samsung.android.bixby.agent.dummy",
        "com.samsung.android.svoice",
        "com.samsung.android.app.sketchbook",
        "com.samsung.android.app.interpreter",
        "com.samsung.android.photoremasterservice"
    };

    private static readonly HashSet<string> DeepAiPackages = new(StringComparer.Ordinal)
    {
        "com.google.android.aicore",
        "com.google.android.as",
        "com.google.android.as.oss",
        "com.google.android.privatecomputeservices",
        "com.google.android.federatedcompute",
        "com.google.android.ondevicepersonalization.services",
        "com.samsung.android.bixby.ondevice.enus",
        "com.samsung.android.bixby.ondevice.frfr",
        "com.samsung.android.bixby.ondevice.esus",
        "com.samsung.android.bixbyvision.framework",
        "com.samsung.android.offline.languagemodel",
        "com.samsung.android.intellivoiceservice",
        "com.samsung.android.aicore",
        "com.samsung.android.smartsuggestions",
        "com.samsung.android.vision.model",
        "com.samsung.android.visionintelligence",
        "com.samsung.android.visual.cloudcore"
    };

    private static readonly string[] CorePackageFragments =
    [
        "font", "dialer", "incall", ".telecom", "telephony", ".phone", "phone.", "contacts",
        "systemui", "launcher", "inputmethod", "keyboard", "setupwizard", "permissioncontroller",
        "packageinstaller", "webview", "networkstack", ".ims", "ims.", ".ril", "ril.",
        "cellbroadcast", "emergency", "credential", "keystore", "keychain", "biometric",
        "fingerprint", "accessibility", "talkback", "systemupdate", "softwareupdate", "updatecenter",
        ".settings", "providers.settings", "providers.media", "providers.downloads", "documentsui",
        "externalstorage", ".mtp", ".usb", "vklayer", "gamedriver", ".gpu", "coreapps",
        ".wifi", "wifi.", "bluetooth", ".nfc", ".wfc", "wfc.", ".rcs", "rcs.",
        "messaging", ".sms", "sms.", ".overlay.", "devicepolicy"
    ];

    private static readonly HashSet<string> CorePackages = new(StringComparer.Ordinal)
    {
        "com.android.systemui",
        "com.android.settings",
        "com.android.phone",
        "com.android.server.telecom",
        "com.android.providers.telephony",
        "com.android.providers.contacts",
        "com.android.providers.downloads",
        "com.android.providers.downloads.ui",
        "com.android.providers.media",
        "com.android.documentsui",
        "com.android.externalstorage",
        "com.android.shell",
        "com.android.bluetooth",
        "com.android.nfc",
        "com.android.camera2",
        "com.android.emergency",
        "com.android.keychain",
        "com.samsung.android.honeyboard",
        "com.sec.android.app.launcher",
        "com.sec.android.app.camera",
        "com.samsung.android.messaging",
        "com.samsung.android.dialer",
        "com.samsung.android.incallui",
        "com.samsung.android.app.telephonyui",
        "com.samsung.android.providers.contacts",
        "com.samsung.android.fmm",
        "com.samsung.android.service.stplatform",
        "com.samsung.android.scs",
        "com.samsung.android.callassistant",
        "com.google.android.safetycore",
        "com.osp.app.signin",
        "com.samsung.android.samsungpass",
        "com.samsung.sdm",
        "com.sec.android.soagent",
        "com.wssyncmldm",
        "com.google.android.inputmethod.latin",
        "com.google.android.dialer",
        "com.google.android.webview"
    };

    private static readonly HashSet<string> CarrierOptionalPackages = new(StringComparer.Ordinal)
    {
        "com.att.dh",
        "com.att.dtv.shaderemote",
        "com.att.myWireless",
        "com.att.tv",
        "com.att.tv.watchtv",
        "com.aura.jet.att",
        "com.aura.oobe.att",
        "com.aura.oobe.kddi",
        "com.aura.oobe.samsung",
        "com.aura.oobe.samsung.gl",
        "com.aura.oobe.vodafone",
        "com.ironsrc.aura.tmo", // T-Mobile AppSelector
        "com.dti.amx",
        "com.dti.att",
        "com.dti.bouyguestelecom",
        "com.dti.samsung",
        "com.dti.telefonica",
        "com.dti.tim",
        "com.dti.tracfone",
        "com.ironsource.appcloud.oobe.hutchison",
        "com.sprint.android.musicplus2033",
        "com.sprint.android.musicplus2033.vpl",
        "com.sprint.care",
        "com.sprint.fng",
        "com.sprint.w.v8",
        "com.tmobile.pr.mytmobile",
        "com.vzw.hss.myverizon",
        "com.vzw.hss.widgets.infozone.large",
        "com.cricketwireless.minus",
        "fr.bouyguestelecom.tv.android",
        "com.orange.owtv",
        "hu.telekom.telekomtv"
    };

    public static IEnumerable<string> ConfiguredPackageIds => ClutterPackages
        .Concat(SimpleApps)
        .Concat(SimpleExtraApps)
        .Concat(ThirdPartyPreloadPackages)
        .Concat(SamsungOptionalPackages)
        .Concat(SamsungAdditionalApps)
        .Concat(DeSamsungAdditionalPackages)
        .Concat(GoogleOptionalPackages)
        .Concat(GoogleEverydayApps)
        .Concat(DeGoogleCriticalExceptions)
        .Concat(DeGoogleAdditionalPackages)
        .Concat(AiPackages)
        .Concat(DeepAiPackages)
        .Concat(CarrierOptionalPackages)
        .Concat(CarrierProfile.RequestedIds)
        .Distinct(StringComparer.Ordinal);

    private static readonly HashSet<string> ReviewedPackages = ConfiguredPackageIds.ToHashSet(StringComparer.Ordinal);

    public static bool IsCoreProtected(CatalogPackage package)
    {
        if (package.Protected) return true;
        if (package.Risk == "Critical" && !DeGoogleCriticalExceptions.Contains(package.Package)) return true;
        if (CorePackages.Contains(package.Package) || CarrierProfile.GetKeepReason(package.Package) is not null) return true;
        return CorePackageFragments.Any(fragment => package.Package.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }

    public static bool CanChange(CatalogPackage package) =>
        !IsCoreProtected(package) && ReviewedPackages.Contains(package.Package);

    public static bool CanDisable(CatalogPackage package, bool isSystem) =>
        CanChange(package) && (isSystem || SimpleApps.Contains(package.Package) || SimpleExtraApps.Contains(package.Package) ||
                               IsAiTarget(package.Package) || CarrierProfile.IsRequestedOptional(package.Package));

    public static bool CanUninstall(CatalogPackage package, bool isSystem) =>
        isSystem && CanChange(package);

    public static bool Matches(string profile, CatalogPackage package, bool isSystem = true)
    {
        if (!CanDisable(package, isSystem)) return false;
        return profile == FullDebloat
            ? Profiles.Any(candidate => candidate != FullDebloat && MatchesScope(candidate, package))
            : MatchesScope(profile, package);
    }

    private static bool MatchesScope(string profile, CatalogPackage package) => profile switch
    {
        SimpleDebloat => ClutterPackages.Contains(package.Package) || SimpleApps.Contains(package.Package) ||
                         SimpleExtraApps.Contains(package.Package) || ThirdPartyPreloadPackages.Contains(package.Package) ||
                         IsOptionalSamsung(package.Package) || IsOptionalGoogle(package.Package) ||
                         package.Package == "com.samsung.android.bixby.wakeup",
        FullDeSamsung => package.Category == "Samsung" &&
                         (IsOptionalSamsung(package.Package) || SimpleApps.Contains(package.Package) ||
                          SimpleExtraApps.Contains(package.Package) || ClutterPackages.Contains(package.Package) ||
                          DeSamsungAdditionalPackages.Contains(package.Package) || IsAiTarget(package.Package)),
        FullDeGoogle => package.Category == "Google" &&
                        (IsOptionalGoogle(package.Package) || SimpleExtraApps.Contains(package.Package) ||
                         DeGoogleCriticalExceptions.Contains(package.Package) ||
                         DeGoogleAdditionalPackages.Contains(package.Package) || IsAiTarget(package.Package)),
        DeAi => IsAiTarget(package.Package),
        CarrierDebloat => IsCarrierCandidate(package.Package),
        _ => false
    };

    private static bool IsOptionalSamsung(string package) =>
        SamsungOptionalPackages.Contains(package) || SamsungAdditionalApps.Contains(package);

    private static bool IsOptionalGoogle(string package) =>
        GoogleOptionalPackages.Contains(package) || GoogleEverydayApps.Contains(package);

    private static bool IsAiTarget(string package) => AiPackages.Contains(package) || DeepAiPackages.Contains(package);

    public static bool IsCarrierCandidate(string package) =>
        CarrierProfile.HasRequestedId(package) || CarrierOptionalPackages.Contains(package);

    public static string GetRisk(CatalogPackage package) =>
        package.Risk is "High" or "Critical" ? package.Risk :
        DeepAiPackages.Contains(package.Package) || CarrierProfile.GetFeatureImpact(package.Package) is not null ||
        package.Package == "com.samsung.android.scloud" ? "High" : package.Risk;

    public static bool RequiresTypedConfirmation(CatalogPackage package) =>
        package.Risk == "Critical" || DeepAiPackages.Contains(package.Package);

    public static string GetDescription(string profile) => profile switch
    {
        SimpleDebloat => "Optional Samsung, Google, and partner apps in one preset. Keeps the Play Store and Play services. Review anything you use.",
        FullDeSamsung => "Expert cleanup of reviewed Samsung apps and services, including Galaxy Store, Cloud, and Galaxy AI. Keeps Phone, One UI, Samsung Account, and firmware updates.",
        FullDeGoogle => "Expert mode. Targets Google Play services, Play Store, Google Services Framework, and reviewed Google apps. Expect Google-dependent features to stop working.",
        DeAi => "Gemini, Bixby, AI Core, on-device models, and related services. This can affect captions, suggestions, translation, and AI features in other apps.",
        CarrierDebloat => "Reviewed carrier apps, AppCloud, and diagnostics. Use the Carrier review filter plus Show absent to inspect all listed IDs and protected entries.",
        FullDebloat => "Combines Simple, Carrier, De-AI, Full De-Google, and Full De-Samsung. This includes Google Play services, Galaxy Store, and reviewed on-device AI.",
        _ => string.Empty
    };

    public static bool IsExpert(string profile) => profile is FullDeGoogle or FullDeSamsung or DeAi or FullDebloat;
}
