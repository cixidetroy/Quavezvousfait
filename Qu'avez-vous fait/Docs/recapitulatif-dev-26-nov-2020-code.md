# Le bureau carbone — ce qui a été codé le 26 novembre : 2020

*Écrit le 26 novembre 2026, à la fin de la session de développement avec Claude Code. Branche `proto-1840`. Il répond à `Docs/2020/PROMPT-DEV.md`. La narration de référence reste `Docs/2020/Le_Bureau_Carbone_2020_v4_1.md`.*

## Ce qui est dans le jeu

### Les images des tickets
- Pour un ticket de 1960 ou de 2020, le jeu cherche `Resources/Melissa/tickets <année>/<nom>.png`, puis `Resources/Provisoire/tickets <année>/<nom>.png`. Quand Melissa ajoute un dessin sous le même nom, il remplace le provisoire, sans rien changer au code.
- En 1960, les dessins de Melissa (autocar, vélo, voiture) restent prioritaires ; les 5 autres tickets viennent du provisoire. Les tickets de 1840 ne changent pas.
- Les images provisoires ont un fond clair opaque : au chargement, le jeu rend ce fond transparent. Il repère aussi la case de gauche, où il écrit les caractéristiques. Le fichier lui-même n'est pas modifié.
- Les tickets provisoires de 2020 sont plus hauts que ceux de Melissa : ils sont centrés sans être déformés.

### Les terrains
- Il y a maintenant 7 terrains. La route, le rail et l'eau gardent leurs couleurs de 1840. L'air passe en violet #8E6BBF et le tram en orange #F28C28, en 1960 aussi. L'espace est bleu nuit #2B2D5C (tirets étoilés) et la galerie brune #8B5A3C (trait bordé de noir).
- Une carte ne roule que sur son terrain. Le monorail roule sur le rail.

### Les 21 transports et les 9 mondes
- Chaque monde a 5 cartes, d'après `transports-2020.json`.
- **Valeurs de test (PROVISOIRE)** : vitesse, places, coût, fumée et améliorations sont dans un seul bloc, en tête de `Outils/2020/gen2020.ps1`. Les 3 cartes communes sont communes, les 2 cartes propres à chaque monde sont rares.
- **Billets de test** : 2 F par place, sauf Lina (N10) et Nina (N21), à 0 F de billet et 0 F de bonus. Les bonus sont ceux de la V4.1.

### Le passage de 1960 à 2020
- Le futur décidé à la fin de 1960 mène à son monde de 2020 : Accélérer → VI, Démanteler → VE, Réparer → PJ, Conquérir → ES, Commercer → MM, Cohabiter → EM, Explorer → ES, Exposer → MV, Se suffire → AH, S'abriter → ST, Replanter → PJ, Préserver → MV.
- L'origine (A, B ou C) est mémorisée. Le deck est converti carte par carte avec la table de l'origine. Améliorations, Suies, Primes et actions passent telles quelles. L'argent ne passe pas, comme en 1960.
- **Archives** : les issues réellement enregistrées en 1840 et en 1960, et l'état du corridor de 1960, passent en 2020. Un dossier qui n'est jamais venu n'y est pas.
- **ES** : le lundi de la semaine 1, la ligne lunaire s'ouvre. Une navette lunaire, en plus du deck, est posée en haut de la pioche : elle est dans la première main.
- À la fin de 1960, le bouton « Passer à 2020 · Ville insatiable » (par exemple) lance 2020. F8 fait le même passage. F5 permet de commencer en 2020 en choisissant le monde et l'origine.

### Les dossiers
- Les 36 dossiers sont lus dans la V4.1 : ville, places, fenêtre, bonus et les six textes. Chaque monde en a 23 ou 24 disponibles.
- **Variantes de jeu** : N04, N08, N12, N13, N16 (PJ : fenêtre 3), N18 et N21. La ville, les places, la fenêtre et la phrase du guichet changent ensemble (« à Lille » devient « à Liège », « demain » devient « dans deux jours »…).
- **Phrases selon l'origine** (PJ01, ES01, PJ02, ES02, MV02) : elles s'affichent dans la lettre, sous la demande.
- **Échos** : ils s'affichent en italique dans la lettre, seulement si l'issue ancienne est réellement enregistrée. Gaston Pirard n'est cité que depuis C, Anouk Lievens (ES01) que depuis B.

### La programmation
- Le dossier exclusif vient au jour 1. En MM, Nina vient avec Félix au jour 1, même fenêtre.
- N16 et N17 viennent en semaine 2, N18 en semaine 3, Lina au jour 9.
- Les dossiers de monde partagé et d'origine viennent toujours. À partir du jour 2, l'un d'eux passe en tête du tirage chaque jour. Au plus tard, ils viennent en fin de semaine 2.
- Le reste est tiré parmi les communs : 2 ou 3 par jour, 18 à 22 dans la partie, au moins 2 chaque jour (Lina n'est jamais seule au jour 9).

### La fin
- **Clôture du jour 9** : tous ceux qui attendent dans la file ou sur le banc reçoivent l'issue REFUS. Les trajets en route vont au bout, et le bonus est versé s'ils arrivent dans le délai. Le bilan attend ces arrivées.
- **Corridor N16–N18** : une seule conclusion, d'après le tableau à 8 lignes de la V4.1.
- **Épilogues** (écran de fin) : l'agence d'abord, avec le texte de l'issue de Lina. Puis le corridor. Puis 3 conséquences : le dossier du monde, ceux de monde partagé et d'origine, puis les autres dans l'ordre des arrivées.
- **Score** : l'argent final, moins 1 F par Suie restante (pénalité acceptée, à tester). La pénalité est réglée dans l'époque (`penaliteSuie`) et ne s'applique pas avant 2020.

### La carte de test (PROVISOIRE)
- Elle reprend la carte de 1960, avec ses lignes de rail du lundi (Bruxelles–Namur, Bruxelles–Lille, Lille–Paris).
- Monde par monde, elle ajoute : la colonie lunaire et la ligne lunaire (ES) ; Londres par un rail Lille–Londres (ES et EM, pour Sarah, OB) ; le tram transfrontalier Bruxelles–Lille et Gand–Lille (EM) ; l'avion vers Londres et Paris (MM) ; la sortie extérieure et des galeries Bruxelles–Sortie, Bruxelles–Anvers et Bruxelles–Liège (ST).
- La colonie et la sortie sont posées à la main sur le dessin de Melissa, avec leur rond.

## Choix faits en codant (à confirmer)

- Les valeurs de test des cartes et des billets (voir plus haut).
- La carte de test, dont Londres par le rail en ES et en EM : le récap le laisse « à revoir ».
- **Le vendredi de 2020** garde l'atelier du deck. Le dernier jeudi, après la clôture, il y a encore un vendredi d'atelier avant la fin, comme en 1840 et 1960.
- **Les échos** : la V4.1 donne la règle, pas les phrases. Je les ai écrites (`Outils/2020/gen2020-textes.json`, rubrique `echos`), à relire. Il y en a pour N01, N03, N04, N05, N07, N10, N11, N12, N13, N16, ES02, PJ01, ES01, OA, OB et OC.
- **Les habillages de monde** (« VI : clinique géante »…) sont des notes, pas des phrases : ils ne sont pas affichés. Seules les phrases courtes de Lina (VI, AH, ST) le sont.
- Les intros des 9 mondes et les noms courts des 8 conclusions du corridor sont écrits par moi, à relire.
- N08 en ST et N18 en ST : le « niveau administratif » n'existe pas encore, la ville de base est gardée.
- La navette d'ES est une carte en plus dans le deck (pas une carte du deck déplacée).

## Ce qui reste

- La carte de 2020 : colonie lunaire, niveaux de Sous terre, Londres pour ES et EM.
- Les chiffres des cartes, les billets, les bonus (dont N18 en VI).
- Les lignes du lundi et les événements du vendredi en 2020.
- Les dessins de Melissa : `Melissa/tickets 2020/` attend ses 21 tickets. La légende de la carte ne montre pas encore le tram, l'air, l'espace ni la galerie.
- Les lignes du lundi de 1840 (toujours en attente).

## Pour régénérer les données

Lancer `Outils/1960/gen1960.ps1`, puis `Outils/2020/gen2020.ps1` : `powershell -File <script> -Root <dossier du projet>`. Le second lit la V4.1, `Docs/2020/transports-2020.json` et `gen2020-textes.json`.

## Tests

- 73 tests de règles, dont 9 nouveaux pour 2020 : le passage du deck (12 cas origine × monde), la navette et la ligne lunaire d'ES, les 9 mondes et leurs variantes, la programmation obligatoire (12 combinaisons monde × origine, 25 parties chacune), le corridor (8 cas), la clôture du jour 9, la pénalité de Suie, les échos, et un robot qui joue de 1840 à la fin de 2020.
- 4 tests d'interface. Tous les tests sont verts.
