# Site de jeux vidéo — version Blazor

Site web de présentation de logiciels, de projets et de clips de jeux vidéo PC, réécrit en **Blazor WebAssembly** (.NET 11).

## Lancer en local
Ouvrir `SiteJeuxVideos.slnx` dans Visual Studio 2026 (charge de travail « ASP.NET et développement web »), puis Ctrl+F5. En ligne de commande : `dotnet run`.

## Modifier le contenu
Tout le contenu (jeux, vidéos, projets, logiciels) est dans `Models/SiteData.cs`. Pour ajouter un jeu, ajouter une ligne dans `Jeux` : la page `clips/<slug>` est créée automatiquement.

Les couleurs sont regroupées en haut de `wwwroot/css/site.css`.

## Publication
Le workflow `.github/workflows/pages.yml` compile et publie le site sur GitHub Pages à chaque push sur `master` (Settings › Pages › Source : GitHub Actions). Les anciennes adresses `.html` sont redirigées vers les nouvelles pages.
