using System.Collections.Generic;

namespace MonsterBait
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue",
            ["1. General"] = "1. Général",
            ["General"] = "Général",
            ["Enabled"] = "Activé",
            ["RewardK"] = "Récompense (K)",
            ["DevMenuEnabled"] = "Menu de test activé",
            ["DevMenuKey"] = "Touche du menu de test",
            ["Volume"] = "Volume",
            ["2. Shop"] = "2. Magasin",
            ["3. Bait"] = "3. Appât",
            ["4. Lure"] = "4. Attirance",
            ["5. Dev"] = "5. Dev",
            ["PriceK"] = "Prix (K)",
            ["MaxInShop"] = "Max en magasin",
            ["MaxOwned"] = "Max possédés",
            ["FuseSeconds"] = "Remontage (s)",
            ["ShowSeconds"] = "Durée du spectacle (s)",
            ["Cymbals"] = "Cymbales",
            ["Disco"] = "Disco",
            ["Fanfare"] = "Fanfare",
            ["Breakdance"] = "Breakdance",
            ["Radius"] = "Rayon",
            ["CallNearest"] = "Appeler le plus proche",
            ["Distract"] = "Distraire",
            ["DistractRadius"] = "Rayon de distraction",
            ["DistractedGrace"] = "Délai d'attirance",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Vend le robot-appât au magasin. Chaque joueur a besoin du mod. Prend effet après un redémarrage du jeu.",
            ["1. General|Volume"] = "Volume de la musique et des sons de l'appât sur cet ordinateur.",
            ["2. Shop|PriceK"] = "Prix au magasin, en milliers (3K $ par défaut). Prend effet après un redémarrage du jeu.",
            ["2. Shop|MaxInShop"] = "Nombre max d'appâts en vente par visite du magasin. Prend effet après un redémarrage du jeu.",
            ["2. Shop|MaxOwned"] = "Nombre max d'appâts que l'équipe peut posséder à la fois. Prend effet après un redémarrage du jeu.",
            ["3. Bait|FuseSeconds"] = "Secondes entre l'allumage et le début du spectacle (il se remonte tout seul).",
            ["3. Bait|ShowSeconds"] = "Durée du spectacle. Le ramasser le met en pause. À la fin, le robot casse.",
            ["3. Bait|Cymbals"] = "Autorise le spectacle des cymbales.",
            ["3. Bait|Disco"] = "Autorise le spectacle disco.",
            ["3. Bait|Fanfare"] = "Autorise le spectacle de trompette.",
            ["3. Bait|Breakdance"] = "Autorise le spectacle de breakdance.",
            ["4. Lure|Radius"] = "Les monstres à moins de ce nombre de mètres marchent vers l'appât pendant qu'il joue.",
            ["4. Lure|CallNearest"] = "Si aucun monstre n'est à portée, le plus proche du niveau vient à la place.",
            ["4. Lure|Distract"] = "Les monstres arrivés à l'appât n'ont d'yeux que pour le spectacle : ils ne remarquent pas les joueurs (ils ripostent quand même si on les frappe).",
            ["4. Lure|DistractRadius"] = "Distance max entre un monstre et l'appât pour qu'il soit distrait.",
            ["4. Lure|DistractedGrace"] = "Un monstre compte encore comme attiré pendant ce nombre de secondes après que le spectacle arrête de l'attirer (pour le contrat Appât mortel de Taxman Contracts).",
            ["5. Dev|DevMenuEnabled"] = "Menu de test de l'hôte.",
            ["5. Dev|DevMenuKey"] = "Ouvre le menu de test (aussi accessible depuis le Sokenzane Dev Hub, F9).",
        };
    }
}
