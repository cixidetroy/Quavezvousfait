# Prompt pour la session de dev — Le bureau carbone, finitions avant la fin de la jam (v2)

*Préparé le 27 novembre 2026 avec Sophie, après ton état des lieux. Remplace la v1 : la v1 avait été écrite avant de lire tes récaps du 26 nov., d'où les conflits. Ce qui est déjà fait n'est pas redemandé.*

---

Tu travailles sur **Le bureau carbone** (Unity), branche `proto-1840`. La jam se termine dans 3 jours. Tu fais **tout ce document, dans l'ordre**, un commit par bloc, puis Sophie refait un test. Le but : **un jeu plus simple à jouer** et des décisions qui se sentent. Chaque point doit servir le joueur ; ce qui n'était pas assez utile a été retiré (voir la fin).

## 0. Réponses à tes questions

- **Réglages de l'essai 1 pour 1840** : garder `comptoirEntier: true`, `main: 5` et le canal `bru-anv-s`. **Couper** `cartesGardees: 0` et `trajetsRestent: false` : ce sont deux gestes de plus, Sophie trouve déjà qu'il y a trop à cliquer, et A + B + D rendait le jeu trop facile (61 % à l'heure). Le trombone ne doit plus apparaître quand `cartesGardees` vaut 0.
- **La caisse** : réglé. Le « 17 F » de la v1 datait d'avant ton correctif ; ton explication (argent du matin + voyageur parti pas encore arrivé) tient. Rien à faire.
- **L'étiquette « sous chaque personnage »** : abandonnée, les bordereaux du comptoir le font déjà.
- **Le clic droit pour retirer un véhicule** : abandonné, le clic droit reste « annuler ». Le glisser vers la main suffit.
- **« La raison s'écrit en message »** : à remplacer partout par une petite étiquette papier (bloc 4). Aucun bandeau de texte à l'écran.

## Règles de travail

- Interface valable pour les 3 époques, testée sur 1840.
- Couleur = information seulement (vert route, rouge rail, bleu eau ; bleu = où, rouge = quand). Étiquettes en papier crème, écrites à la main, une seule à la fois.
- Animations courtes (0,2 à 0,6 s), passables d'un clic.
- Durées, tailles et seuils nouveaux regroupés à un seul endroit, marqués `// RÉGLAGE`.

## Bloc 1 — Jouer plus simplement : partir du voyageur

Aujourd'hui il faut choisir un voyageur, un ticket, puis viser une ville ou un tronçon. Avec le comptoir entier, il y a toujours un voyageur choisi : on s'en sert pour supprimer le troisième geste. Maquette cliquable : « Le voyageur d'abord » (https://claude.ai/artifact/LgHgSr9C99yM8kvp1sSu5D#play-Main).

- [ ] **Les tickets parlent du voyageur choisi.** Dès qu'un voyageur est choisi, chaque ticket de la main affiche sur sa partie droite, à la main :
  - s'il peut l'emmener : « arrive mardi soir · à l'heure » (ou « en retard »), et « +1 place » s'il reste de la place ;
  - sinon, le ticket pâlit et dit pourquoi : « 1 place : il en faut 2 », « pas d'eau vers Paris », « trop lent : 2 tronçons ».
  Un ticket est « possible » s'il atteint la ville du voyageur depuis Bruxelles ou depuis le bout d'un trajet posé, avec la règle actuelle (vitesse = nombre de tronçons).
- [ ] **Un clic sur un ticket possible le pose directement** : le chemin le plus court jusqu'à la ville du voyageur (la règle actuelle du clic sur une ville), et le voyageur monte. Plus besoin de viser la carte. La pose libre (clic sur un tronçon, glisser) reste possible pour qui veut.
- [ ] **Au survol d'un ticket possible** : le trajet se dessine en aperçu sur la carte, et le jour d'arrivée se marque au crayon sur le calendrier, à côté de la date limite en rouge. Quand on passe d'un ticket à l'autre, la marque se déplace.
- [ ] **Un trajet déjà posé qui passe par la ville du voyageur choisi** et a assez de place : son véhicule s'encadre de vert. Un clic dessus fait monter le voyageur.
- [ ] **Dans l'autre sens** : au survol d'un trajet posé, les bordereaux du comptoir qui peuvent y monter se soulèvent un peu. Un clic sur l'un d'eux le fait monter.

## Bloc 2 — Prévisualiser les conséquences

- [ ] **Date d'arrivée d'un voyageur à bord** : au survol de son médaillon ou du véhicule, l'étiquette « arrive mardi soir · à l'heure ».
- [ ] **« Revenez demain »** au survol : le jour où il revient, −1 F de bonus par nuit, et s'il risque d'arriver en retard. **« Oust »** au survol : « billet perdu ».
- [ ] **Trajet incomplet** (le voyageur descend avant sa ville) ou **impossible à temps** : une étiquette de mise en garde au moment de poser, sans interdire.

## Bloc 3 — L'argent qu'on va gagner

- [ ] **Le bénéfice prévu à côté de chaque véhicule posé**, en petit : billets + bonus (si à l'heure) − frais. Les frais se comptent une fois par ticket.
- [ ] **Au survol du trajet**, le détail : billets, bonus, frais, bénéfice.
- [ ] **Recalcul immédiat** quand un passager monte ou descend.
- [ ] **La caisse sépare le réel de l'attendu** : sous « Caisse : 12 F », une ligne au crayon « attendu ce soir : +9 F » (trajets préparés) et « en route : +12 F » (voyages en cours). Garder le « reste X F » qui sert au contrôle d'achat.

## Bloc 4 — Les retours immédiats

- [ ] **« Complet ! »** : quand un véhicule est plein, ses places s'allument l'une après l'autre, puis « Complet ! » écrit à la main. Pas de bonus d'argent.
- [ ] **« +4 F »** qui flotte au-dessus du bénéfice quand un passager monte dans un trajet déjà posé (le joueur voit qu'il gagne sans payer un véhicule de plus).
- [ ] **Action impossible** : le ticket tremble et revient, avec une étiquette qui dit pourquoi. Remplace tous les messages actuels.
- [ ] **La Suie** : finir ce qui existe : la tache qui vole devient une petite carte Suie qui part dans la défausse (le compteur de la défausse monte).
- [ ] **Les cartes bougent** : de la pioche à la main le matin, de la main à la défausse le soir, du billet du soir vers le deck.

## Bloc 5 — La nuit

- [ ] **L'ordre** : départs (avec la Suie), véhicules qui avancent, arrivées, pièces vers la caisse, calendrier.
- [ ] **Un tampon sur le dossier** de chaque voyageur qui termine : « À l'heure », « En retard » ou « Voyage non réalisé » (refusés du soir et « Oust »).
- [ ] **Les pièces volent jusqu'à la caisse**, le chiffre monte.
- [ ] **Le bilan de la nuit** en grand avant le billet du soir : arrivées, recettes, frais, voyages encore en route, total. Style du registre (déjà grossi hier).
- [ ] **La croix au crayon** se trace sur le jour qui se termine.
- [ ] **Un bouton pour passer la nuit** d'un coup.

## Bloc 6 — L'atelier

- [ ] **Avant / après d'une amélioration** : anciens chiffres barrés, nouveaux à côté, avec une petite animation sur le ticket.

## Retiré parce que pas assez utile maintenant

Les prolongements en pointillé (le bloc 1 pose à la place du joueur), le clic droit pour retirer un véhicule, les trois états du médaillon, le bilan au survol de la tasse, les points d'accroche pour les sons (aucun son dans le projet), l'animation du retrait d'une carte, la transformation des tickets entre époques.

## À la fin

- Tests existants verts. Ajouter un test pour le bloc 1 : avec un voyageur choisi, un clic sur un ticket possible pose le plus court chemin et le fait monter ; un ticket impossible ne pose rien.
- Un récap court sur le modèle de `recapitulatif-dev-26-nov-playtest-1840.md` : chaque case faite ou non, les réglages choisis. Ne pousse rien sans l'accord de Sophie.
