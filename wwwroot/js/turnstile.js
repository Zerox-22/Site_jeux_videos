// Petit pont entre Blazor et Cloudflare Turnstile (widget anti-robot).
window.zeroxTurnstile = {
    rendre: function (element, cleSite, dotnet) {
        var envoyer = function (jeton) { dotnet.invokeMethodAsync('JetonRecu', jeton || ''); };
        var essayer = function (restants) {
            if (window.turnstile) {
                element.__widgetId = window.turnstile.render(element, {
                    sitekey: cleSite,
                    language: 'fr',
                    theme: 'dark',
                    callback: envoyer,
                    'expired-callback': function () { envoyer(''); },
                    'error-callback': function () { envoyer(''); }
                });
            } else if (restants > 0) {
                setTimeout(function () { essayer(restants - 1); }, 200);
            } else {
                dotnet.invokeMethodAsync('ChargementImpossible');
            }
        };
        essayer(75);   // attend jusqu'à 15 s le chargement du script Cloudflare
    },
    reinitialiser: function (element) {
        if (window.turnstile && element && element.__widgetId !== undefined) {
            window.turnstile.reset(element.__widgetId);
        }
    },
    retirer: function (element) {
        if (window.turnstile && element && element.__widgetId !== undefined) {
            window.turnstile.remove(element.__widgetId);
        }
    }
};
