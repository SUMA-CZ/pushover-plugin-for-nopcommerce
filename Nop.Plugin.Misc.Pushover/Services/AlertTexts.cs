using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Stores;
using Nop.Services.Localization;
using Nop.Services.Stores;

namespace Nop.Plugin.Misc.Pushover.Services;

/// <summary>
/// Texts of pushed alerts, in the default admin language (EVT-3), and the store they belong to
/// </summary>
public class AlertTexts
{
    private static readonly Dictionary<string, string> _english = PushoverResources.English;

    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly IStoreService _storeService;
    private readonly LocalizationSettings _localizationSettings;

    private int? _languageId;

    public AlertTexts(ILanguageService languageService,
        ILocalizationService localizationService,
        IStoreService storeService,
        LocalizationSettings localizationSettings)
    {
        _languageService = languageService;
        _localizationService = localizationService;
        _storeService = storeService;
        _localizationSettings = localizationSettings;
    }

    public async Task<int> GetLanguageIdAsync()
    {
        if (_languageId.HasValue)
            return _languageId.Value;

        var id = _localizationSettings.DefaultAdminLanguageId;
        if (id == 0 || await _languageService.GetLanguageByIdAsync(id) == null)
            id = (await _languageService.GetAllLanguagesAsync()).FirstOrDefault()?.Id ?? 0;
        _languageId = id;
        return id;
    }

    /// <summary>
    /// Resource "Plugins.Misc.Pushover.{key}" in the admin language, formatted with the arguments. The English text is
    /// used for a language added after the installation, and for a text that cannot be formatted
    /// </summary>
    public async Task<string> GetAsync(string key, params object[] args)
    {
        // a missing text is not logged: the entry would not carry the plugin's prefix and could become an alert (LOG-7)
        var name = PushoverDefaults.ResourcePrefix + key;
        var english = _english.GetValueOrDefault(name, string.Empty);
        var text = await _localizationService.GetResourceAsync(name, await GetLanguageIdAsync(), false, english);
        if (args.Length == 0)
            return text;

        try
        {
            return string.Format(text, args);
        }
        catch (FormatException)
        {
            return string.Format(english, args);
        }
    }

    public async Task<string> GetEnumAsync<TEnum>(TEnum value) where TEnum : struct =>
        await _localizationService.GetLocalizedEnumAsync(value, await GetLanguageIdAsync());

    /// <summary>
    /// The store with the id, else the first store
    /// </summary>
    public async Task<Store> GetStoreAsync(int storeId = 0)
    {
        var store = storeId > 0 ? await _storeService.GetStoreByIdAsync(storeId) : null;
        return store ?? (await _storeService.GetAllStoresAsync()).FirstOrDefault();
    }

    /// <summary>
    /// Absolute URL of an admin page of the store (EVT-5, LOG-6)
    /// </summary>
    public static string AdminUrl(Store store, string path) =>
        string.IsNullOrEmpty(store?.Url) ? string.Empty : $"{store.Url.TrimEnd('/')}/Admin/{path}";
}
