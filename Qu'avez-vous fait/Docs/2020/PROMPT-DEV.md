# Prompt pour la session de dev — Le bureau carbone, 2020

*À coller tel quel dans la session Claude Code du projet Unity (dossier « Qu'avez-vous fait »). Préparé le 26 novembre 2026.*

---

Tu travailles sur **Le bureau carbone** (Unity). Le projet contient 1840 jouable et les règles de 1960 (voir `Docs/recapitulatif-dev-23-24-nov.md` et `Docs/recapitulatif-dev-26-nov-1960.md`). Cette session ajoute **l'acte III, 2020**. Sophie a déjà rangé les fichiers :

| Emplacement | Rôle |
|---|---|
| `Docs/2020/Le_Bureau_Carbone_2020_v4_1.md` | **Fait foi** pour la narration : 36 dossiers, issues, échos, corridor, épilogues, programmation (sections 00 à 07). |
| `Docs/2020/decisions-2020-transports.md` | Transports, terrains, couleurs, passage du deck, ce qui est à revoir. |
| `Docs/2020/transports-2020.json` | Les mêmes décisions en données (21 transports, 7 terrains, passage du deck par origine et par monde). À intégrer au format JSON du jeu, comme `Docs/bureau-carbone-1960-donnees.json`. |
| `Assets/BureauCarbone/Resources/Provisoire/tickets 1960/` (8) et `tickets 2020/` (21) | Tickets **provisoires**, générés par IA, déjà aux couleurs de terrain. |
| `Assets/BureauCarbone/Resources/Melissa/` | Les dessins de Melissa. Elle a déjà `tickets 1960/` (autocar, vélo, voiture) ; `tickets 2020/` est créé, vide. |
| `Docs/2020/assets-2020-manquants.md`, `Docs/2020/prompts-assets-2020.md` | Ce qui reste à dessiner (pour info, rien à coder). |
| `Docs/2020/apercus/` | Planches d'aperçu des tickets. |

## 0. Avant de coder

Ne déplace pas ces fichiers. Garde toujours `Provisoire/` et `Melissa/` séparés : ne copie jamais un fichier provisoire dans `Melissa/`.

## 1. Les images : Melissa d'abord, le provisoire sinon

- Pour chaque ticket, le jeu charge le fichier de `Melissa/tickets <année>/` s'il existe, sinon celui de `Provisoire/tickets <année>/` du même nom. Aucun changement de code ne doit être nécessaire quand Melissa ajoute un dessin.
- Les tickets de 1840 de Melissa ne changent pas.
- En 1960, Melissa a déjà autocar, vélo et voiture : ils restent prioritaires ; les 5 autres viennent du provisoire.

## 2. Les terrains et leurs couleurs

- 7 terrains : route, rail, eau (couleurs de 1840 inchangées), **air** #8E6BBF, **tram** #F28C28, **espace** #2B2D5C, **galerie** #8B5A3C.
- Air et tram existent déjà en 1960 : leur appliquer ces couleurs aussi (tronçons et tickets).
- Une carte ne roule que sur les tronçons de son terrain. Le monorail est « rail ».

## 3. Les transports de 2020

- 21 transports, 5 par monde (3 communs + 2 propres), d'après `transports-2020.json`.
- **Les chiffres ne sont pas fixés** (vitesse, places, coût, fumée, rareté = `null`). Mets des valeurs de test pour pouvoir jouer, regroupées à un seul endroit et marquées `// PROVISOIRE`. Ne cherche pas à les équilibrer.

## 4. Le passage de 1960 à 2020

- Le monde de 2020 est déjà choisi par la règle de 1960 (score des futurs). Si ce n'est pas codé, le coder d'après `Docs/recapitulatif-dev-26-nov-1960.md`, section 4.
- Mémoriser l'**origine** (A, B ou C) : elle change certaines phrases (PJ, ES, MV) et le dossier d'origine (OA, OB, OC).
- Le deck de fin 1960 est converti carte par carte avec `passage_deck_1960_2020` ; améliorations, Suies, Primes et actions passent telles quelles.
- En ES : le lundi de la semaine 1, la ligne lunaire s'ouvre et une navette lunaire est posée en haut de la pioche.

## 5. Les dossiers de 2020

D'après la V4.1 :
- 36 dossiers : 21 communs (N01–N21), 9 exclusifs (V01, VE01, PJ01, ES01, MM01, EM01, MV01, AH01, ST01), 3 des mondes partagés (PJ02, ES02, MV02), 3 d'origine (OA, OB, OC). Une partie en a 23 ou 24 disponibles et en programme 18 à 22.
- Pour chacun : ville, places, fenêtre, bonus, textes GUICHET, À TEMPS, EN RETARD, MAUVAISE VILLE, REFUS, BANC.
- **Variantes de jeu** : quand le monde change la ville, les places ou la fenêtre (N04, N08, N12, N13, N16 en PJ, N18, N21), changer ensemble ville, places, fenêtre et texte.
- **Échos** : phrases conditionnelles qui lisent les issues réellement enregistrées en 1840 et en 1960. Si l'issue n'existe pas, ne rien afficher. Ne jamais inventer une réussite ancienne.
- Billets non fixés, sauf N10 (Lina) et N21 (Nina) : billet 0 F, bonus 0 F.

## 6. Programmation (section 07, à tester)

- Le dossier exclusif du monde apparaît au jour 1.
- Toujours présents : le dossier exclusif, le dossier de monde partagé s'il y en a un, le dossier d'origine, N16, N17, N18 et N10 (Lina).
- N16 et N17 en semaine 2, N18 en semaine 3, Lina au jour 9.
- En MM : N21 apparaît avec MM01 au jour 1, même fenêtre.
- Le reste est tiré parmi les communs.

## 7. Règles de fin

- **Délais** : jours du calendrier, apparition comprise, jours fermés compris (comme 1840 et 1960).
- **Clôture du jour 9** : tout voyageur en file ou sur le banc reçoit l'issue REFUS. Les trajets en route vont jusqu'au bout, bonus compris s'ils arrivent dans le délai. Le bilan attend ces arrivées.
- **Corridor N16–N18** : une seule conclusion collective, calculée après les dernières arrivées, selon le tableau à 8 lignes de la section 05 (1 = arrivé à temps, 0 sinon).
- **Épilogues** : Lina selon son issue (coopérative, reprise seule, vente, renoncement), la conclusion du corridor, 2 ou 3 conséquences de dossiers rencontrés.
- **Bilan** : argent final et Suies restantes. **Pénalité acceptée, à tester** : −1 F par Suie restante sur le score final.

## 8. Ne pas coder pour l'instant

- La carte de 2020 (colonie lunaire, niveaux de Sous terre, Londres pour ES et EM). Pour tester, une carte de test est permise si elle est clairement marquée provisoire.
- Les lignes du lundi (sauf la ligne lunaire d'ES) et les événements du vendredi en 2020.
- Les billets, les bonus et les chiffres des cartes.
- Les visuels de 2020 hors tickets (voir la liste des assets manquants chez Sophie).

## 9. À la fin

- Des tests de règles pour : le passage du deck (12 cas origine × monde), la programmation obligatoire, le tableau du corridor (8 cas), la clôture du jour 9, la pénalité de Suie.
- Un récap court, sur le modèle de `Docs/recapitulatif-dev-23-24-nov.md` : ce qui est codé, les choix faits en codant, ce qui reste. Ne pousse rien sans l'accord de Sophie.
