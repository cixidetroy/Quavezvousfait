# Le bureau carbone — 1840 : une partie de P6 dans le jeu (récapitulatif du 28 nov.)

## Fait

Tout est dans `Assets/BureauCarbone/Resources/bureau-carbone-v0.json`. Le JSON n'accepte pas de commentaires `// RÉGLAGE` : chaque valeur changée porte le champ `"reglage": "P6, 28 nov."` (le jeu l'ignore), et le deck porte `"reglage": "PROVISOIRE, 28 nov. : …"`.

| Ticket | Avant (vitesse · places · frais · rareté) | Maintenant |
|---|---|---|
| Cavalier | 2 · 1 · 2 F · commune | **3 · 1 · 3 F** · commune |
| Messager | 3 · 1 · 4 F · commune | **retiré** |
| Malle-poste | 2 · 2 · 4 F · rare | 2 · 2 · **2 F · commune** |
| Diligence | 1 · 3 · 2 F · rare | 1 · **4** · 2 F · **commune** |
| Voilier | 1 · 4 · 3 F · commune | 1 · 4 · **2 F** · commune |
| Bateau à vapeur | 2 · 4 · 2 F · fume 2 · rare | inchangé |
| Train | 3 · 6 · 2 F · fume 2 · rare | 3 · 6 · **3 F** · fume 2 · rare |

| Tronçon | Avant | Maintenant |
|---|---|---|
| Gand–Ostende (route) | 3 | **2** |
| Anvers–Londres (mer) | 3 | **2** |
| Bruxelles–Anvers (canal) | 2 | **1** |
| Lille–Paris (route) | 5 | **4** |

- **Deck de départ, PROVISOIRE** : 2 cavaliers, **2 malles-postes** (à la place des 2 messagers), 2 voiliers, 1 rare et 1 action au hasard.
- **Les demandes ne changent pas.**
- **Tests** : tous verts (83 de règles, 8 d'écran). Ajustés aux nouvelles valeurs : les tests qui utilisaient le Messager prennent le Cavalier (même vitesse 3), les frais du Cavalier passent à 3 F, le trajet Gand–Ostende arrive un jour plus tôt, le deck, les raretés.

## Conséquences à connaître

- **Il ne reste que 2 rares : le Bateau à vapeur et le Train, les deux qui fument.** Le billet du soir (2 rares parmi 3) et l'atelier du jeudi (2 rares) proposent donc **toujours** ces deux-là. Le « ?rare » du deck de départ est aussi l'un des deux. Avec la main choisie, c'est une pente vers la Suie.
- **Le passage vers 1960** : la table de passage transformait le Messager (en vélo pour Essor, en avion pour Ouverture, en train électrique pour Enracinement). Ses lignes restent dans le JSON, mais ne servent plus. Les 2 malles-postes deviennent 2 autocars (Essor), 2 trains électriques (Ouverture) ou 2 trams (Enracinement). En Ouverture, plus rien ne donne l'avion.
- **Le simulateur** : « P6 » y applique encore aussi les demandes assouplies.

## Les textes qui parlent encore du Messager

- **Aucun texte vu par le joueur** : ni lettre, ni texte de guichet, ni issue, ni atelier, ni billet du soir. Il n'y a pas de tutoriel écrit.
- **Restent, invisibles pour le joueur** :
  - les 3 lignes `"de": "messager"` des tables de passage 1840 → 1960 ;
  - `Scripts/UI/GameView.cs` : le nom de son dessin (`Melissa/ticket_vehicule/messager.png`, gardé) et un commentaire ;
  - `Outils/1960/gen1960.ps1` : le générateur de 1960 remet des messagers dans le deck de départ de 1960 s'il est relancé.

## Les cinq demandes (non modifiées)

Une seule phrase par voyageur : sa réplique au guichet, qui est aussi sa lettre. Le délai est la fenêtre : un délai de 1 jour veut dire arriver le jour même.

### D04 · Auguste Delcourt — Londres, 3 jours, 3 places (vient le jour 2)
> « Je vais à Londres acheter des machines pour la filature Delcourt. Des ouvrières y font grève, et nos concurrents modernisent leurs ateliers. Je pense sauver des emplois ; mes ouvriers craignent que je les remplace. »

- Rien sur le délai ni sur le nombre de personnes (3 places, mais il parle seul).
- Urgence implicite : les concurrents. S'il est en retard : « Un concurrent achète les machines ».

### D05 · Edward Hargreaves — Londres, 3 jours, 1 place (vient le jour 3, après D04 ou D06)
> « À Londres, je défendrai un crédit pour la filature Delcourt. Le prêt créera des emplois, sans doute, mais exigera des bénéfices. Les ouvriers et les actionnaires ne demanderont pas toujours la même chose. »

- Rien sur le délai.
- Seule trace d'urgence, quand il attend sur le banc : « Hargreaves voit chaque heure perdue comme une occasion offerte aux autres. »

### D06 · Louise Verbruggen et les cinq fileuses — Gand, 2 jours, 6 places (vient le jour 4, après D04 ou D05)
> « Six places pour Gand : nous allons remplacer les grévistes de la filature Delcourt. Je sais que notre arrivée affaiblira leur lutte. Mais ici nous n'avons pas de salaire. Que feriez-vous avec six familles à nourrir ? »

- Le nombre est écrit deux fois : « Six places », « six familles ».
- Le délai n'est pas dit. Urgence sur le banc : « Les fileuses se demandent si leur futur poste sera encore disponible. »
- Refusées : « Louise emmène les cinq autres chercher six places ailleurs. »
- Seul le Train a 6 places : le groupe oblige à prendre le train, ou à le refuser.

### D10 · Élisabeth Claes et ses deux élèves — Gand, 1 jour (le jour même), 3 places (vient le jour 3)
> « Je conduis deux élèves voir une locomotive à Gand. Ils rêvent de progrès, mais l'un d'eux m'a demandé pourquoi le ciel devient gris autour des gares. Je n'ai pas encore trouvé de bonne réponse. »

- Le nombre est dit : elle et « deux élèves ».
- Le délai n'est pas dit dans sa réplique, mais l'issue ratée le suppose : « La visite manque son horaire ».
- Avec 3 places et le jour même, **seul le Train** peut l'emmener (Bruxelles–Gand : 2 étapes ; la Diligence de 4 places met 2 jours, la Malle-poste n'a que 2 places, il n'y a pas d'eau jusqu'à Gand). Sa réplique parle justement de la locomotive et du ciel gris autour des gares : elle semble dure exprès.

### D15 · La famille Janssens — Londres, 4 jours, 4 places (vient le jour 5)
> « Quatre places pour Londres, puis le bateau pour l'Amérique. Nous avons vendu notre maison. Je crois que ce départ nous donnera une vie meilleure ; nos enfants, eux, auraient préféré rester à Bruxelles. »

- Le nombre est dit : « Quatre places ».
- L'urgence est écrite : « puis le bateau pour l'Amérique ». En retard : « La famille manque son bateau ».
- Le délai lui-même n'est pas dit.

**En résumé** : aucune réplique ne donne le délai en jours. L'urgence est écrite pour D15 (le bateau) et sous-entendue pour D04 (les concurrents) et D10 (l'horaire). Le nombre de personnes est écrit pour D06, D10 et D15, pas pour D04 (3 places, mais il parle seul).

Rien n'est poussé.
