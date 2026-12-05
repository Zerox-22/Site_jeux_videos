namespace SiteJeuxVideos.Models;

/// <summary>
/// Clés publiques des services en ligne. Elles sont faites pour être visibles dans le navigateur :
/// la sécurité repose sur la sécurité par ligne (RLS) de Supabase et sur la clé SECRÈTE de Turnstile,
/// qui n'est enregistrée que dans le tableau de bord Supabase (jamais ici).
/// </summary>
public static class ConfigurationSite
{
    public const string SupabaseUrl = "https://yroiipocidguahujbial.supabase.co";
    public const string SupabaseClePublique = "sb_publishable_Dktq0mvXnfYg9w-TrnyS-g_qmMy2U41";
    public const string TurnstileCleSite = "0x4AAAAAAGgZXilQSr_vKneY";
}
