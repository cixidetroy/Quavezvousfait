# Les sons du jeu (30 nov.)

*Demande de Sophie : choisir au mieux les sons pour le jeu, dans la banque d'Evan (`Sons - Evan/`, à la racine du dépôt). Les sons ont été choisis d'après leur nom et leur durée : je n'ai pas pu les écouter. À vérifier à l'oreille.*

Les fichiers copiés sont dans `Assets/BureauCarbone/Resources/Sons/`, renommés d'après leur rôle. Le code est dans `Scripts/UI/Sons.cs`. Les volumes se règlent dans `Reglages.cs`, bloc « les sons ». La touche **M** coupe le son et le remet. Il n'y a aucun son pendant les tests en batch.

## Musique

| Fichier | Origine | Quand |
|---|---|---|
| musique_valse.ogg | `Assets/musiques/Waltz.ogg` (1 min 45, copie) | en boucle, dès l'écran titre, et en 1840 |
| musique_1960.mp3 | `Assets/musiques/Kevin MacLeod - Parisian.mp3` (copie, 30 nov.) | en boucle pendant une partie de 1960 ; la valse revient à l'accueil |
| musique_2020.mp3 | `Assets/musiques/A cup of tea.mp3` (copie, 30 nov.) | en boucle pendant une partie de 2020 |

Les musiques d'Evan ne sont pas utilisées : elles ont été faites pour ses autres jeux (Gypt, Ma valise, Platon). La valse colle mieux à 1840.

## Bruitages

| Fichier | Origine (Sons - Evan/…) | Quand |
|---|---|---|
| clic.ogg | Gypt/Ui Click | un bouton ou un écriteau, s'il n'a pas son propre son |
| survol_1 à 3.ogg | Ma valise/Hover01 à 03 | survol de ce qui grossit (tickets, bordereaux, écriteaux) |
| erreur.ogg | Ma valise/Error | un refus (le petit papier qui dit pourquoi) |
| page.ogg | Gypt/Page | la lettre s'ouvre ; une page du registre tourne |
| papier_glisse.ogg | Ma valise/SlideObject | la lettre se replie vers l'enveloppe |
| voyageur_choisi.ogg | Platon/ClicPoints | clic sur un bordereau (lettre déjà lue) |
| ticket_prend.ogg | Ma valise/TakeClick | ticket soulevé ; pris au casier ; billet du soir choisi |
| ticket_repose.ogg | Ma valise/Click02 | ticket reposé ; rendu au casier |
| ticket_pose.ogg | Gypt/Wood | ticket posé sur la carte |
| vehicule_roule.ogg | Platon/ObjetsMouv | le véhicule lâché roule jusqu'à sa place |
| retirer.ogg | Ma valise/ObjectOut | véhicule retiré, voyageur descendu |
| monter.ogg | Ma valise/Checklist | un voyageur monte |
| complet.ogg | Ma valise/FinishTask | « Complet ! » |
| tampon.ogg | Ma valise/Passport | tampons des arrivées, « Refusé », fiches du registre |
| piece.ogg | Gypt/Gold | chaque pièce qui tombe dans la caisse ; un achat du lundi |
| crayon_1 à 5.ogg | Platon/Ecrit01 à 05 | la croix au crayon sur le jour fini |
| registre.ogg | Ma valise/Book | le registre s'ouvre |
| rideau.ogg | Gypt/BlocSlide | le rideau de fer tombe ou se lève |
| horloge.ogg | Ma valise/Tic-Tac | pendant que les véhicules avancent, la nuit |
| suie.ogg | Gypt/Calcaire | la Suie part dans la pioche |
| cartes_defausse.ogg | Gypt/SlideButon | « Finir la journée » : la main part |
| guichet_ouvre.mp3 | Gypt/ouverture | le guichet ouvre, le matin |
| amelioration.ogg | Gypt/New Attribute | un ticket amélioré |
| fin_semaine.ogg | Ma valise/JingleYesScore | l'écran de fin de semaine (une fois) |
| fin_epoque.ogg | Gypt/Musiques/VictoireIntro | la fin de l'époque (une fois) |

## Non utilisés, à garder en tête

- **Gypt/Village fond** (2 min 15) : une ambiance de fond possible derrière la valse, mais elle a peut-être été faite pour l'Égypte. À écouter.
- **Ma valise/JingleNoScore** : un jingle triste, si la fin doit varier selon le résultat.
- **Ma valise/Alert** : un avertissement possible pour un voyageur qui sera en retard.
