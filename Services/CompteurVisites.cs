using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace SiteJeuxVideos.Services;

/// <summary>
/// Compteur de visites mondial : un seul total partagé par tous les visiteurs,
/// stocké sur le service gratuit Abacus (https://abacus.jasoncameron.dev).
/// Une visite = une session de navigateur (onglet ouvert) : recharger la page
/// ou changer de page ne recompte pas.
/// Mode propriétaire : ouvrir la page « /moi » (ou le site avec « ?proprietaire=oui »)
/// marque ce navigateur ; ses visites ne sont alors plus comptées. L'entrée par « /moi »
/// n'est jamais comptée, même en navigation privée ou après effacement des données.
/// </summary>
public sealed class CompteurVisites(HttpClient http, IJSRuntime js, NavigationManager nav)
{
    private const string Service = "https://abacus.jasoncameron.dev";
    private const string Espace = "zerox-22-site-jeux-videos";
    // Nouveau compteur ouvert le 28/12/2026 : l’ancien compteur reste intact.
    private const string Cle = "visites-20261228-r2";
    private const string MarqueSession = "zerox22-visite-comptee";
    private const string MarqueProprietaire = "zerox22-proprietaire";

    private Task<long?>? enCours;

    /// <summary>Vrai si ce navigateur est celui du propriétaire (visites non comptées).</summary>
    public bool EstProprietaire { get; private set; }

    /// <summary>Prévient l'affichage quand le mode propriétaire change.</summary>
    public event Action? Modifie;

    /// <summary>Active ou désactive le mode propriétaire pour ce navigateur.</summary>
    public async Task DefinirProprietaireAsync(bool actif)
    {
        try
        {
            if (actif)
            {
                await js.InvokeVoidAsync("localStorage.setItem", MarqueProprietaire, "1");
            }
            else
            {
                await js.InvokeVoidAsync("localStorage.removeItem", MarqueProprietaire);
            }
        }
        catch
        {
            // Stockage indisponible : le réglage vaut au moins pour cette visite.
        }
        EstProprietaire = actif;
        Modifie?.Invoke();
    }

    /// <summary>Renvoie le total des visites, ou null si le service ne répond pas.</summary>
    public Task<long?> ObtenirTotalAsync() => enCours ??= ChargerAsync();

    private async Task<long?> ChargerAsync()
    {
        EstProprietaire = await DeterminerProprietaireAsync();
        var dejaComptee = EstProprietaire || await LireMarqueAsync();
        var action = dejaComptee ? "get" : "hit";   // hit = +1, get = lecture seule

        try
        {
            var reponse = await http.GetFromJsonAsync<ReponseAbacus>($"{Service}/{action}/{Espace}/{Cle}");
            if (reponse is null)
            {
                return null;
            }

            if (!dejaComptee)
            {
                await EcrireMarqueAsync();
            }
            return reponse.Value;
        }
        catch (HttpRequestException ex) when (dejaComptee && ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            // Avant la première nouvelle visite, le compteur n’existe pas encore.
            return 0;
        }
        catch
        {
            enCours = null;   // permet un nouvel essai plus tard
            return null;
        }
    }

    private async Task<bool> DeterminerProprietaireAsync()
    {
        var requete = new Uri(nav.Uri).Query.ToLowerInvariant();
        var chemin = nav.ToBaseRelativePath(nav.Uri).Split('?', '#')[0].Trim('/').ToLowerInvariant();
        try
        {
            if (chemin == "moi" || requete.Contains("proprietaire=oui"))
            {
                await js.InvokeVoidAsync("localStorage.setItem", MarqueProprietaire, "1");
                return true;
            }
            if (requete.Contains("proprietaire=non"))
            {
                await js.InvokeVoidAsync("localStorage.removeItem", MarqueProprietaire);
                return false;
            }
            return await js.InvokeAsync<string?>("localStorage.getItem", MarqueProprietaire) == "1";
        }
        catch
        {
            return chemin == "moi" || requete.Contains("proprietaire=oui");
        }
    }

    private async Task<bool> LireMarqueAsync()
    {
        try
        {
            return await js.InvokeAsync<string?>("sessionStorage.getItem", MarqueSession) == "1";
        }
        catch
        {
            return false;   // stockage indisponible (navigation privée stricte) : on compte
        }
    }

    private async Task EcrireMarqueAsync()
    {
        try
        {
            await js.InvokeVoidAsync("sessionStorage.setItem", MarqueSession, "1");
        }
        catch
        {
            // Ignoré : au pire, un rechargement recomptera la visite.
        }
    }

    private sealed class ReponseAbacus
    {
        public long Value { get; set; }
    }
}
