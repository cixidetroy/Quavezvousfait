# Le bureau carbone — où en est le jeu (26 novembre 2026, soir)

*Résumé à garder, et à coller tel quel dans une conversation Claude (chat) pour reprendre le design sans le dépôt. Il couvre tout ce qui a été codé le 26 novembre. Les détails sont dans les récaps datés du dossier `Docs/`.*

## Le jeu en une phrase

Un jeu de gestion d'agence de voyage à Bruxelles, joué en trois actes : 1840, 1960, 2020. Chaque acte dure 3 semaines, avec un guichet ouvert du mardi au jeudi, soit 9 journées jouées. Les voyageurs arrivent avec une demande (ville, places, délai). Le joueur pose des tickets de transport sur une carte, avec un deck de cartes. Les choix de chaque acte décident du monde de l'acte suivant.

## Ce qui est jouable aujourd'hui (Unity, branche `proto-1840`)

### Le calendrier, commun aux trois actes
Lundi, une ligne s'ouvre. Du mardi au jeudi, le guichet est ouvert. Le vendredi, c'est l'atelier du deck : épurer ou améliorer une carte, puis en prendre une parmi 3. Le week-end est fermé. Les délais comptent les jours du calendrier, jours fermés compris.

### 1840
Il est complet. Une seule question reste ouverte : **les lignes du lundi de 1840 n'ont pas encore été données**, donc rien ne s'ouvre le lundi.

### 1960 : trois mondes
- Le monde vient de la fin de 1840 : **Essor** (beaucoup de Suie), **Ouverture** (beaucoup de voyageurs vers l'étranger) ou **Enracinement** (sinon).
- Chaque monde a 5 cartes parmi 8 transports, 29 dossiers et ses lignes du lundi. Le tram et l'avion apparaissent.
- Le deck de 1840 se transforme carte par carte. L'argent ne passe pas.
- À la fin de 1960, un des 4 futurs du monde l'emporte. Son score vaut 2 points par dossier-signature arrivé à temps, plus 1 point par semaine où son signal de pratique est vérifié (2 au plus). Le joueur ne voit ce compteur qu'à la fin, avec une phrase factuelle.
- Le corridor de Liège a une seule résolution : Accord aménagé, Tracé imposé ou Sursis.
- **Visuels provisoires (IA)**, un jeu par monde : carte, vitre de l'agence, comptoir, calendrier, caisse, bordereau, lettre, pancartes, tasse, registres, banc, petits véhicules, tampons. Melissa les remplacera sous les mêmes noms, sans changement de code.

### 2020 : neuf mondes
- Le futur de 1960 mène au monde de 2020 :

| Futur de 1960 | Monde de 2020 |
|---|---|
| Accélérer | Ville insatiable (VI) |
| Démanteler | Monde des vestiges (VE) |
| Réparer, Replanter | Pays-jardin (PJ) |
| Conquérir, Explorer | Ère spatiale (ES) |
| Commercer | Monde-Marché (MM) |
| Cohabiter | Europe mosaïque (EM) |
| Exposer, Préserver | Musée vivant (MV) |
| Se suffire | Autarcie heureuse (AH) |
| S'abriter | Sous terre (ST) |

- L'origine (A Essor, B Ouverture, C Enracinement) est gardée. Elle change le dossier d'origine (OA, OB, OC), quelques phrases de mémoire, et la conversion du deck (12 tables, une par origine et par monde).
- Chaque monde a 5 cartes (vélo, autocar, train, plus 2 cartes à lui). Les chiffres des cartes sont **provisoires** (valeurs de test).
- Chaque partie a 23 ou 24 dossiers disponibles, et 18 à 22 sont programmés. Le dossier du monde vient le jour 1, N16 et N17 en semaine 2, N18 en semaine 3, Lina le jour 9. Les dossiers de monde partagé et d'origine viennent toujours.
- **Échos** : une phrase d'archive dans la lettre, seulement si l'issue ancienne a vraiment été jouée en 1840 ou en 1960.
- **Fin de 2020** :
  - Au jour 9, tout voyageur en attente reçoit l'issue REFUS. Les trajets en route terminent, et le bonus est versé s'ils arrivent dans le délai.
  - Le corridor N16–N18 se conclut d'après le tableau à 8 lignes.
  - Les épilogues : l'agence (selon l'issue de Lina), le corridor, 3 conséquences.
  - Le score est l'argent moins 1 F par Suie restante (à tester).
- La **carte de 2020 est une carte de test** : celle de 1960, plus la colonie lunaire, la sortie de Sous terre, des galeries, le tram transfrontalier et Londres par le rail en ES et en EM.

## Décisions prises en codant, à valider par Sophie

1. **L'argent** ne passe pas d'un acte à l'autre.
2. **1960** :
   - Les améliorations des cartes de 1960 ont été inventées.
   - Les signaux de pratique ont été interprétés (par exemple, « deux dossiers dans un même véhicule »).
   - Certaines phrases de variantes ont été complétées.
3. **2020** :
   - Valeurs de test des 21 cartes. Les 2 cartes propres à chaque monde sont rares.
   - Billets de test : 2 F par place.
   - Londres est relié par un rail Lille–Londres provisoire en ES et en EM, pour que Sarah (OB) puisse arriver.
   - Le vendredi d'atelier a encore lieu après la clôture du jour 9.
   - La navette d'ES est une carte ajoutée au deck, pas une carte déplacée.
   - Les échos, les intros des 9 mondes et les noms courts des 8 conclusions du corridor ont été écrits par Claude : à relire.
   - Les « habillages de monde » de la V4.1 sont des notes de design : ils ne sont pas affichés.
4. **Visuels de 1960** :
   - Le bordereau dessiné est en largeur : il est affiché moins haut.
   - La grille du calendrier est petite.
   - Le registre ouvert est un peu étiré en Ouverture.

## Ce qui reste à faire

- Les lignes du lundi de 1840.
- Les événements du vendredi (1840, 1960, 2020).
- La vraie carte de 2020 : colonie lunaire, niveaux de Sous terre, Londres pour ES et EM.
- Les chiffres des cartes, les billets et les bonus de 2020 (équilibrage).
- Les dessins de Melissa : tickets de 2020, visuels de 1960, portraits de 1960, légende de la carte avec l'air, le tram, l'espace et la galerie, cartes Suie, Prime et actions de 1960, écrans de transition.
- Le choix de la ligne du lundi parmi plusieurs (pour l'instant elle est imposée).

## Où trouver quoi dans le dépôt

| Quoi | Où |
|---|---|
| Récap 1960 (règles) | `Docs/recapitulatif-dev-26-nov-1960-code.md` |
| Récap 2020 | `Docs/recapitulatif-dev-26-nov-2020-code.md` |
| Récap des visuels de 1960 | `Docs/1960/recapitulatif-visuels-1960-code.md` |
| Narration de 2020 (fait foi) | `Docs/2020/Le_Bureau_Carbone_2020_v4_1.md` |
| Données de 1960, régénérées par script | `Outils/1960/gen1960.ps1` |
| Données de 2020, régénérées par script (lancer celui de 1960 avant) | `Outils/2020/gen2020.ps1` |
| Textes écrits pour le jeu | `Outils/1960/gen1960-textes.json`, `Outils/2020/gen2020-textes.json` |
| Images | `Resources/Melissa/…` d'abord, sinon `Resources/Provisoire/…` (même nom) |

Tests : 73 tests de règles et 5 tests d'interface, tous verts. Un robot joue une partie entière de 1840 à la fin de 2020.
