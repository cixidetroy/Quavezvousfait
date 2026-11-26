# Prompt pour la session de dev — Le bureau carbone, visuels de 1960

*À coller tel quel dans la session Claude Code du projet Unity (dossier « Qu'avez-vous fait »). Préparé le 26 novembre 2026. À faire après (ou avec) `Docs/2020/PROMPT-DEV.md`, qui règle déjà les tickets.*

---

Tu travailles sur **Le bureau carbone** (Unity). Les règles de 1960 sont décrites dans `Docs/recapitulatif-dev-26-nov-1960.md`. Cette session branche les **visuels provisoires de 1960**. Sophie les a déjà rangés ; ne les déplace pas.

## Où sont les fichiers

Tout est dans `Assets/BureauCarbone/Resources/Provisoire/1960/` (images générées par IA, en attendant Melissa) :

| Dossier | Contenu |
|---|---|
| `carte/` | `carte_essor.png`, `carte_ouverture.png`, `carte_enracinement.png` : fond de carte du monde de 1960. **Même taille (1920 × 1080) et même cadrage que `Melissa/map.png`** : les côtes se superposent, les positions des villes ne changent pas. Ces cartes n'ont **ni villes ni noms** : les points et les noms des villes doivent être dessinés par le code (ou par un calque à part), comme sur `map.png`. |
| `bureau/essor/`, `bureau/ouverture/`, `bureau/enracinement/` | Les objets du guichet, un jeu par monde : `comptoir`, `calendrier`, `registre_ferme`, `registre_ouvert`, `caisse`, `tasse`, `pancarte_attendez`, `pancarte_revenez`, `lettre`, `enveloppe`, `bordereau`, `banc`. Ouverture a en plus `caisse_monnaie` (plateau de pièces et billets). PNG à fond transparent. |
| `vitre/` | `vitre_essor.png`, `vitre_ouverture.png`, `vitre_enracinement.png` : la vue par la fenêtre de l'agence, une par monde (image 1536 × 1024, la fenêtre occupe le haut, le bas est un aplat). |
| `vehicules/` | Les 8 petits véhicules qui roulent sur la carte : `autocar`, `voiture`, `velo`, `car_ferry`, `train_electrique`, `train_de_nuit`, `avion`, `tram_vicinal`. Fond transparent, vus de profil. |
| `objets/` | `piece`, `tache_suie`, `valise` (voyageur qui attend sa correspondance), `tampon_dore` et `tampon_argente` (rareté du billet du soir), `tampon_prix` (rond rouge du bordereau). |

Les tickets de 1960 sont déjà traités par `Docs/2020/PROMPT-DEV.md` (`Provisoire/tickets 1960/`).

## Ce qu'il faut faire

1. **Melissa d'abord, le provisoire sinon** (même règle que pour les tickets). Pour chaque image, le jeu cherche d'abord `Resources/Melissa/1960/<même chemin>` puis `Resources/Provisoire/1960/<même chemin>`. Crée les dossiers vides correspondants sous `Melissa/1960/` (déjà faits par Sophie : vérifie seulement). Ne copie jamais un fichier provisoire dans `Melissa/`.
2. **Choisir le jeu de visuels selon le monde de 1960** (Essor, Ouverture ou Enracinement, choisi par la cascade de fin 1840) : carte, objets du bureau et vitre du monde.
3. **La carte** : remplacer le fond de 1840 par la carte du monde ; garder les mêmes coordonnées de villes et de tronçons. Vérifier à l'écran qu'aucune ville ne tombe sur un dessin décoratif (contrôle fait sur Enracinement : rien ne se chevauche).
4. **Les objets du guichet** : remplacer, pour 1960, les éléments dessinés aujourd'hui par le code ou par les images de 1840 (lettre, enveloppe, bordereau, tampon du prix, calendrier, registre fermé et ouvert, pancartes, tasse « Finir la journée », banc, caisse). Les positions restent celles de `ecran-de-jeu` (doc du dev). Le texte écrit par le jeu (bordereau, registre, calendrier, lettre) se pose par-dessus les images, qui sont vierges.
5. **La vitre** : nouvel élément du décor ; la placer derrière le comptoir, au-dessus, sans cacher la carte. Si la place manque, me le dire avec une capture plutôt que de réduire la carte.
6. **Les véhicules et objets** : petits véhicules des trajets, pièce, tache de suie près de la caisse, valise des correspondances, tampons doré et argenté, tampon rouge du prix.
7. Couleurs des terrains en 1960 : air #8E6BBF et tram #F28C28 (voir `Docs/2020/decisions-2020-transports.md`).

## Ne pas faire

- Ne pas redessiner ni retoucher les images ; ne pas les recadrer autrement qu'au chargement.
- Ne rien changer aux règles de 1960.
- Ne rien pousser sans l'accord de Sophie.

## À la fin

Une capture de l'écran de 1960 dans chacun des 3 mondes, et un récap court : ce qui est branché, ce qui n'a pas trouvé sa place, ce qui manque.
