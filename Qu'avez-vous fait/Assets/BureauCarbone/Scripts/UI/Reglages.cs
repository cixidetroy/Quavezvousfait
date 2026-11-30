using UnityEngine;

namespace BureauCarbone
{
    // Les réglages de l'interface ajoutés pour les finitions de la jam (27 nov.) : durées, tailles, seuils.
    // Tout est ici pour que Sophie les ajuste sans chercher dans le code. Les durées sont en secondes, les tailles en
    // pixels de la scène (1600 x 900).
    public static class Reglages
    {
        // ---- bloc 1 : le voyageur d'abord

        // RÉGLAGE : la petite étiquette écrite sur le ticket pour le voyageur choisi (taille de l'écriture)
        public const int NoteTicketTaille = 24;
        // RÉGLAGE : un ticket qui ne peut pas emmener le voyageur choisi pâlit jusqu'à cette opacité (retouches du 28 nov. : 0,8)
        public const float TicketImpossibleOpacite = 0.8f;
        // RÉGLAGE : en 1840 illustré, le gris posé sur un ticket impossible (sa force vient de l'opacité ci-dessus)
        public static readonly UnityEngine.Color TicketImpossibleGris = new UnityEngine.Color(0.45f, 0.44f, 0.42f);
        // RÉGLAGE : la raison écrite sous un ticket impossible, en rouge foncé
        public static readonly UnityEngine.Color TicketImpossibleRaison = new UnityEngine.Color(0.50f, 0.13f, 0.11f);
        // RÉGLAGE : au survol d'un trajet posé, les bordereaux qui peuvent y monter se soulèvent de tant de pixels
        public const float BordereauSouleve = 16f;
        // RÉGLAGE : après avoir quitté le trajet survolé, le temps pour aller cliquer un bordereau soulevé
        public const float BordereauSouleveDelai = 1.6f;

        // RÉGLAGE (1840 illustré, 28 nov.) : le bordereau du comptoir grossit au survol, pour être lisible
        public const float BordereauSurvolTaille = 1.6f;
        // RÉGLAGE (1840 illustré) : le creux des tronçons courbes, en fraction de leur longueur (10 à 15 %), et leur finesse
        public const float CourbeCreux = 0.12f;
        public const int CourbePoints = 24;
        // RÉGLAGE (1840 illustré) : l’épaisseur des bandes rail, route, eau sur la carte (repère de la carte, 838 de large)
        public const float BandeEpaisseur = 13f;
        // RÉGLAGE (28 nov., glisser le véhicule) : le véhicule lâché roule jusqu’à sa place en tant de secondes ; lâché ailleurs,
        // il rentre dans son ticket en tant de secondes ; sur la carte, il ne penche pas plus que tant de degrés
        public const float VehiculeRoule = 0.5f;
        public const float VehiculeRentre = 0.25f;
        public const float VehiculePenteMax = 20f;   // 29 nov. : 20° (avant 35°), assez pour des chevaux et un piéton
        // RÉGLAGE (29 nov.) : la hauteur d'un véhicule plus haut que large (le Messager) dans sa case de 42 × 28 (avant : 26, il devenait minuscule)
        public const float VehiculeHautMax = 38f;
        // RÉGLAGE (28 nov. (écran final)) : à partir de tant de Suie, la vue par la fenêtre (et celle de la fin de semaine) est enfumée
        public const int VueFumeeSeuil = 6;
        // RÉGLAGE : l'épaisseur du cadre vert d'un véhicule où le voyageur choisi peut monter
        public const float CadreVehiculeEpaisseur = 3f;
        // RÉGLAGE (28 nov., soir) : sur la carte illustrée, les véhicules sont agrandis de tant (avant : 1)
        public const float VehiculeCarte = 2f;
        // RÉGLAGE (28 nov., soir) : sur la carte illustrée, le véhicule d'un trajet du jour est posé à tant de son premier tronçon (0 : la ville de départ, 1 : l'arrivée ; avant : 0,3)
        public const float VehiculePlace = 0.5f;

        // ---- 28 nov. (soir) : les médaillons des passagers sur la carte
        // RÉGLAGE : le diamètre d'un médaillon sur la carte (avant : 22)
        public const float MedaillonCarte = 48f;
        // RÉGLAGE : la part de la hauteur du buste visible dans le rond (plus petit = visage plus gros)
        public const float MedaillonHauteurVue = 0.62f;
        // RÉGLAGE : la hauteur du centre du visage dans le buste (fraction depuis le haut)
        public const float MedaillonTete = 0.47f;
        // RÉGLAGE : le visage est un peu à gauche du milieu de la tête (portraits de trois quarts) : décalage en fraction de la largeur
        public const float MedaillonDecalage = -0.06f;
        // RÉGLAGE : le liseré d'état autour du médaillon : à l'heure, en retard (ou pas jusqu'à sa ville)
        public static readonly Color MedaillonALHeure = new Color(0.20f, 0.55f, 0.25f);
        public static readonly Color MedaillonEnRetard = new Color(0.75f, 0.15f, 0.12f);
        // RÉGLAGE : la couleur de ce cadre (29 nov. soir : doré, comme tout ce qu'on tient et où on peut le poser ; avant : vert #4E8A3A)
        public static readonly Color CadreVehicule = EraTheme.Hex("#D9A21E");

        // ---- 29 nov. (soir) : poser les trajets et les voyageurs, bloc 1 : le langage des états (seulement pendant une action)
        // RÉGLAGE : le doré (ce que je tiens, et où je peux le poser : villes, sièges libres, véhicules où le voyageur peut monter)
        public static readonly Color Dore = EraTheme.Hex("#D9A21E");
        // RÉGLAGE : les tronçons possibles pour le ticket tenu pulsent dans la couleur de leur terrain : une pulsation en tant de secondes,
        // un halo de tant de fois l'épaisseur de la bande (au plus large), et son opacité au plus fort
        public const float PulsePeriode = 1.6f;
        public const float HaloLarge = 2.4f;
        public const float HaloOpacite = 0.35f;
        // RÉGLAGE (30 nov.) : un ticket soulevé, les tronçons possibles : 0 le halo large d'avant ; 1 un trait fin et des pointillés
        // qui avancent ; 2 un halo étroit et pâle, la carte assombrie autour (CiblesVoile : la part d'ombre)
        public static int CiblesStyle = 2;
        public static float CiblesVoile = 0.35f;
        // RÉGLAGE : le ticket tenu : son cadre jaune s'élargit de tant et s'éclaircit de tant (0 : pareil qu'au repos)
        public const float TicketTenuCadre = 1.7f;
        public const float TicketTenuLumiere = 0.45f;

        // ---- 29 nov. (soir), bloc 2 : les demandes sur la carte
        // RÉGLAGE : le diamètre du médaillon d'une demande, posé près de sa ville de destination (repère de la carte)
        public const float MedaillonDemande = 52f;
        // RÉGLAGE : un voyageur déjà réservé : son médaillon pâlit jusqu'à cette opacité
        public const float MedaillonReserve = 0.55f;
        // RÉGLAGE : la taille de la date écrite sous le médaillon (repère de la carte : environ deux tiers à l'écran)
        public const int DemandeDateTaille = 22;

        // ---- 29 nov. (soir), bloc 4 : les sièges sous chaque véhicule posé
        // RÉGLAGE : le diamètre d'un siège, et la taille du compte « 1/2 » (repère de la carte)
        public const float SiegeTaille = 15f;
        public const int SiegeChiffre = 17;

        // ---- 29 nov. (soir), bloc 3 : le fil rouge vers la ville du voyageur choisi
        // RÉGLAGE : l'épaisseur du fil (repère de la carte)
        public const float FilEpaisseur = 5.5f;

        // ---- 29 nov. (soir, « alléger l'écran ») : au repos l'écran se tait ; tout s'allume au survol ou au clic.
        // Chaque aide retirée a son interrupteur : true pour la remettre.
        // RÉGLAGE : les médaillons des demandes près des villes (« avant mar. 4 », « ×2 », « ✓ »)
        public static bool MedaillonsDemandes = false;
        // RÉGLAGE : l'étiquette de date près de la ville accrochée quand on tient un ticket (« Malle-poste · … — arrive jeu. 5 »)
        public static bool EtiquetteCible = false;
        // RÉGLAGE : la bulle au survol d'un billet (main et casier)
        public static bool BulleBillet = false;
        // RÉGLAGE (30 nov., Sophie : « enlever le hover sur les tickets ») : la bulle au survol d'une case du casier (false : aucune)
        public static bool BulleCasier = false;
        // RÉGLAGE (30 nov., Sophie) : la pancarte « Revenez demain » (false : plus de pancarte ; qui n'est pas parti revient le lendemain)
        public static bool PancarteDemain = false;
        // RÉGLAGE (30 nov.) : la Feuille de route refaite d'après la maquette (false : l'ancienne)
        public static bool FeuilleIllustree = true;
        // RÉGLAGE (30 nov., Sophie : « beaucoup plus petite ») : la taille de la Feuille de route (1 : tout l'écran)
        public const float FeuilleEchelle = 0.68f;
        // RÉGLAGE (30 nov., les étapes) : les relais sur les tronçons (un petit rond creux entre deux étapes), leur taille et leur trait
        public static bool Relais = true;
        public const float RelaisRayon = 4.2f, RelaisTrait = 1.8f;
        // RÉGLAGE : la case 2 du talon dit « étapes par jour » (picto_etapes ; false : l'ancien picto de vitesse)
        public static bool TalonEtapes = true;
        // RÉGLAGE : sur l'aperçu d'un trajet, une lune là où le voyageur dort (et les jours en deux teintes) ; la taille de la lune
        public static bool Lunes = false;
        // RÉGLAGE (30 nov., Sophie) : les mots à côté des billets du casier (« ×2 libre », « sur 2 possédés ») ; false : le billet seul, et « /2 »
        public static bool CasierMots = false;
        // RÉGLAGE (30 nov., Sophie) : au survol d'un ticket, la légende de ses symboles en 1-2 mots (places, étapes par jour, fumée, prix)
        public static bool LegendeBillet = true;
        // RÉGLAGE (30 nov., Sophie) : la fenêtre du deck, une case par sorte de ticket avec sa quantité, sur papier crème (false : l'ancienne)
        public static bool DeckParSorte = true;   // 30 nov. (Sophie : « les lunes, non, on ne fait pas ça »)
        public const float LuneTaille = 14f;
        // RÉGLAGE : la coche au crayon sous le jour d'arrivée du billet survolé, et les barres d'arrivée sous le semainier
        public static bool CocheSemainier = false;
        public static bool BarresSemainier = false;
        // RÉGLAGE : un voyageur est « choisi » seulement quand on clique son bordereau (false : toujours celui du guichet, comme avant)
        public static bool ChoixAuClic = true;
        // RÉGLAGE : la rangée de sièges sous chaque véhicule posé, en permanence (false : seulement sur le véhicule cliqué)
        public static bool SiegesToujours = false;
        // RÉGLAGE : au survol d'un voyageur, le nom de sa ville grossit de tant
        public const float NomVilleSurvol = 1.5f;
        // RÉGLAGE : « Refusé » reste tant de secondes sur le bordereau avant qu'il parte
        public const float RefusTenue = 0.7f;
        // RÉGLAGE : un seul petit fanion par jour d'échéance, sous le nom du jour, avec le nombre de voyageurs (false : un fanion par
        // voyageur, comme avant) ; sa taille, et sa taille quand c'est le jour du voyageur choisi ou survolé (rouge)
        public static bool FanionsParJour = true;
        // RÉGLAGE (30 nov. soir, Gabriel) : à la place des fanions, le visage du voyageur sous son jour (plusieurs : un rond et leur
        // nombre, la liste au survol) ; le diamètre, et celui du jour du voyageur choisi
        public static bool VisagesSemainier = true;
        public const float VisageJour = 28f;
        public const float VisageJourChoisi = 36f;
        public const float FanionJourLarge = 26f;
        public const float FanionJourChoisi = 34f;
        // RÉGLAGE : le registre de 1840 illustré est la galerie des voyageurs arrivés (portrait, bulle « ? » à cliquer) ; false : l'ancien registre de comptes
        public static bool RegistrePortraits = true;
        // RÉGLAGE : le petit résumé de la nuit (post-it) et le bouton « Passer la nuit » (un clic passe déjà les animations)
        public static bool BilanNuit = false;
        public static bool BoutonPasserNuit = false;
        // RÉGLAGE (30 nov.) : le talon des billets en trois cases (places, vitesse, fumée : un pictogramme et un chiffre) ; false : silhouettes et chevrons
        public static bool TalonCases = true;
        // RÉGLAGE (30 nov.) : le registre ouvert sur une double page (maquette ref_arrivees_soir) : tout seul chaque soir d'arrivées, et à l'encrier
        public static bool LivreArrivees = true;

        // ---- 30 nov. : 1960 prend l'écran illustré de 1840 (images de Provisoire/1960-illustre/, une carte et un réseau par monde)
        public static bool Ecran1960Illustre = true;
        // RÉGLAGES (30 nov., Sophie) : la bulle du tampon du prix au survol d'un bordereau ; le nom de l'agence à l'envers sur la
        // vitrine de 1960 ; les trois affiches du carrelage de 1960 (false : recouvertes de carreaux)
        public static bool BulleTampon = false;
        public static bool NomAgenceVitrine = false;
        public static bool SansAffiches1960 = true;
        // RÉGLAGE (30 nov.) : l'écran de fin d'époque illustré (false : l'ancien panneau blanc)
        public static bool FinIllustree = true;
        public static bool EstIllustre(EpoqueData e) => e != null && ((e.id == "1840" && e.Illustre) || (e.id == "1960" && Ecran1960Illustre) || (e.id == "2020" && Ecran2020Illustre));
        // RÉGLAGE (30 nov.) : 2020 reprend l'écran illustré de 1960 (false : l'ancien écran)
        public static bool Ecran2020Illustre = true;

        // ---- bloc 2 : prévisualiser les conséquences

        // RÉGLAGE : combien de temps reste une mise en garde (« descendra à Lille », « en retard ») avant de s'effacer
        public const float MiseEnGardeDuree = 2.5f;

        // ---- bloc 4 : les retours immédiats

        // RÉGLAGE : action impossible, le ticket tremble (durée, et écart en pixels de chaque côté)
        public const float TremblementDuree = 0.4f;
        public const float TremblementAmplitude = 10f;
        // RÉGLAGE : véhicule plein, les places s'allument une à une (intervalle), puis « Complet ! » reste (tenue)
        public const float CompletIntervalle = 0.12f;
        public const float CompletTenue = 1.0f;
        // RÉGLAGE : un véhicule n'annonce « Complet ! » qu'à partir de tant de places (un cavalier seul n'a rien à fêter)
        public const int CompletPlacesMin = 2;
        // RÉGLAGE : « +4 F » qui monte au-dessus du bénéfice (durée, hauteur en pixels du plateau)
        public const float GainDuree = 0.9f;
        public const float GainHauteur = 30f;
        // RÉGLAGE : une carte qui glisse (pioche → main, main → défausse, billet du soir → défausse) : durée, écart entre deux
        public const float CarteVolDuree = 0.4f;
        public const float CarteVolEcart = 0.07f;

        // ---- bloc 5 : la nuit

        // RÉGLAGE : combien de temps un tampon (« À l'heure », « En retard », « Voyage non réalisé ») reste lisible
        public const float TamponTenue = 1.4f;
        // RÉGLAGE : une pièce qui vole jusqu'à la caisse (durée, écart entre deux pièces)
        public const float PieceDuree = 0.45f;
        public const float PieceEcart = 0.12f;
        // RÉGLAGE : la croix au crayon sur le jour qui se termine (durée du tracé)
        public const float CroixDuree = 0.4f;
        // RÉGLAGE : le bilan de la nuit reste affiché tant de secondes (un clic le ferme avant)
        public const float BilanNuitDuree = 3.5f;   // 29 nov. : moins de texte, moins long (avant : 5)
        // RÉGLAGE : la taille de l'écriture du bilan de la nuit
        public const int BilanNuitTaille = 28;

        // ---- choisir sa main (28 nov., 1840). La taille de la main et le nombre de Suie par carte au hasard sont des règles :
        // ReglageMain, dans Scripts/Core/GameState.cs.

        // RÉGLAGE : la main du matin. false = un ticket par place (séparé) ; true = un ticket par transport, avec un badge « ×2 » (regroupé)
        public static bool MainRegroupee = false;
        // RÉGLAGE : un ticket tiré au hasard (Suie) est un peu grisé, jusqu'à cette opacité
        public const float TicketHasardOpacite = 0.8f;

        // ---- le semainier sur 7 jours (30 nov., Gabriel) : samedi et dimanche, jours de repos, avec une croix dessous
        // RÉGLAGE : la couleur de la case du samedi et du dimanche (le dernier chiffre : l'opacité)
        public static readonly Color SemaineWeekendFond = new Color(0.36f, 0.48f, 0.66f, 0.30f);
        // RÉGLAGE : la couleur de leur nom et de la croix dessous
        public static readonly Color SemaineWeekendTexte = EraTheme.Hex("#3C5578");

        // ---- les fanions du semainier (29 nov.) : un par demande du jour, au-dessus de son jour limite
        // RÉGLAGE : la hauteur de la hampe (px de la scène 1600 x 900 ; 17 avant le 29 nov.)
        public const float FanionHaut = 52f;   // 29 nov. (captures) : 52, le drapeau passe au-dessus de « Semaine n »
        // RÉGLAGE : la longueur du drapeau
        public const float FanionLarge = 24f;
        // RÉGLAGE : l'écart entre deux fanions du même jour (côte à côte, 3 au plus)
        public const float FanionEcart = 13f;

        // ---- les sons (30 nov.) : volumes de 0 (muet) à 1 ; les fichiers sont dans Resources/Sons (voir Sons.cs)
        // RÉGLAGE : le volume de tout (musique et bruitages)
        public const float SonGeneral = 1f;
        // RÉGLAGE : la valse en fond
        public const float SonMusique = 0.35f;
        // RÉGLAGE : le petit clic des boutons et des écriteaux
        public const float SonClic = 0.5f;
        // RÉGLAGE : le survol des tickets, des écriteaux et des boutons (0 : pas de son au survol)
        public const float SonSurvol = 0.25f;
        // RÉGLAGE : le refus (le petit papier qui dit pourquoi)
        public const float SonErreur = 0.6f;
        // RÉGLAGE : les tampons (arrivées, « Refusé », billet du soir)
        public const float SonTampon = 0.7f;
        // RÉGLAGE : les pièces qui tombent dans la caisse
        public const float SonPiece = 0.55f;
        // RÉGLAGE : le crayon (la croix sur le jour fini, les fiches du registre)
        public const float SonCrayon = 0.6f;
        // RÉGLAGE : le rideau de fer qui tombe ou se lève
        public const float SonRideau = 0.7f;
        // RÉGLAGE : le tic-tac de l'horloge pendant que les véhicules avancent la nuit
        public const float SonHorloge = 0.4f;
        // RÉGLAGE : les jingles de fin de semaine et de fin d'époque
        public const float SonJingle = 0.7f;
        // RÉGLAGE : tous les autres bruitages (lettre, ticket, véhicule, registre…)
        public const float SonBruitage = 0.7f;
        // RÉGLAGE : un même son n'est pas rejoué à moins de tant de secondes (évite les rafales)
        public const float SonEcartMin = 0.06f;

        // ---- le tiroir des billets (30 nov., Gabriel) : en 1840 illustré, les tickets se rangent contre le bord droit

        // ---- 30 nov. (soir, Sophie, « le casier à droite, la cour en billets », disposition C) : la fenêtre revient à gauche (plus
        // étroite, 214 px), la carte garde sa taille (947 × 523) et se pose juste à côté, la colonne des billets devient la cour
        // (382 px) ; le casier du matin se range au bord droit. Les réglages de Gabriel (Tiroir, Cour, CasierTiroir) restent dans le
        // code, éteints. RÉGLAGE : false, la disposition d'avant (carte au milieu, colonne de tickets à droite)
        public static bool DispositionC = true;

        // RÉGLAGE : false pour revenir à la colonne de tickets toujours ouverte (30 nov. soir : éteint par la disposition C)
        public static bool Tiroir = false;
        // RÉGLAGE (30 nov., Gabriel) : la disposition « la cour » : le tiroir des billets au bord GAUCHE, la carte poussée à
        // gauche (les tickets ouverts passent dessus), et à droite de la carte « la cour », un véhicule par trajet posé.
        // false : la disposition d'avant (carte au milieu, tickets à droite).
        public static bool Cour = false;   // (30 nov. soir : éteint par la disposition C)
        // RÉGLAGE : ce qu'on voit encore d'un ticket rangé, en pixels, au bord droit de l'écran
        public const float TiroirLisiere = 46f;
        // RÉGLAGE (30 nov. soir, Gabriel : « trop sensible ») : rangé, le tiroir ne s'ouvre que quand la souris est SUR la lisière
        // des tickets ; à tant de pixels avant, ils se penchent seulement un peu vers elle
        public const float TiroirApproche = 50f;
        // RÉGLAGE (30 nov. soir, Gabriel) : le casier du matin se range contre le bord gauche comme les tickets (false : toujours ouvert)
        public static bool CasierTiroir = false;   // (30 nov. soir : éteint par la disposition C)
        // RÉGLAGE (30 nov. soir, Gabriel) : rangé, le casier brille d'un halo doré qui palpite (force 0 à 1 ; 0 : pas de halo)
        public const float CasierLueur = 1f;
        // RÉGLAGE (30 nov. soir, Gabriel : « qu'il rentre dès que la souris n'est plus dessus ») : ouvert, le casier reste sorti tant
        // que la souris est à moins de tant de pixels de son bord droit (0 : sur lui seulement), et rentre tant de secondes après
        public const float CasierGarde = 0f;
        public const float CasierAttente = 0.08f;
        // RÉGLAGE : le matin, des cases « place libre » en pointillés dans la main (false : rien, 30 nov. soir, Gabriel)
        public static bool PlacesLibres = false;
        // RÉGLAGE : à l'approche de la souris, les tickets sortent jusqu'à cette part du chemin (avant de s'ouvrir pour de bon)
        public const float TiroirPenche = 0.16f;
        // RÉGLAGE : ouvert, il reste ouvert tant que la souris est à moins de tant de pixels des tickets
        // (30 nov. soir, Gabriel : « plus facile à refermer » : 70 → 16, juste ce que le ticket survolé avance vers la carte)
        public const float TiroirGarde = 16f;
        // RÉGLAGE : la souris partie, il attend tant de secondes avant de rentrer (30 nov. soir : 0,45 → 0,08)
        public const float TiroirAttente = 0.08f;
        // RÉGLAGE (30 nov. soir, Gabriel : « la cour plus mince ») : la largeur du panneau de la cour, à droite de la carte
        public const float CourLargeur = 380f;
        // RÉGLAGE (30 nov., Sophie : « le fond à droite n'est pas joli ») : la cour dans un cadre de bois sombre, sur papier crème (false : l'ancien panneau beige)
        public static bool CourCadre = true;
        // RÉGLAGE : l'écart entre deux tickets qui sortent (ou rentrent) l'un après l'autre, en secondes
        public const float TiroirDecalage = 0.05f;
        // RÉGLAGE : le ressort (plus raide : plus vif ; moins amorti : il dépasse et rebondit davantage)
        public const float TiroirRaideur = 260f;
        public const float TiroirAmorti = 17f;
        // RÉGLAGE : l'inclinaison d'un ticket en mouvement, en degrés par pixel/seconde, et son maximum
        public const float TiroirInclinaison = 0.012f;
        public const float TiroirInclinaisonMax = 9f;
        // RÉGLAGE : rangé, un ticket « respire » : il avance et recule de tant de pixels
        public const float TiroirSouffle = 4f;
    }
}
