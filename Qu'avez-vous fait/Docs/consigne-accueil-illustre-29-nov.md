# Le bureau carbone — l'écran d'accueil illustré (29 nov.)

*Pour la session Claude Code du projet Unity, branche `proto-1840`. Prend la suite de `Assets/BureauCarbone/Resources/Melissa/accueil/CONSIGNE-ACCUEIL.md` (l'accueil du 23 nov., gardée telle quelle). Validé par Sophie le 29 nov. : maquette **C1** de la toile [Le bureau carbone — écran d'accueil illustré](https://claude.ai/artifact/RVswKQNxJAN1bCciMMVcDp#artboard-Bureau-pancarte). Les règles du jeu ne changent pas.*

*Codé le 29 nov. dans `Scripts/UI/TitleScreen.cs`. Réponses de Sophie : la pancarte garde « lundi 2 mars 1840 » ; les images de `Provisoire/1840-illustre/accueil/` sont commitées ; cette consigne est rangée ici, à côté de l'ancienne.*

---

L'écran d'accueil passe au style illustré de l'écran de jeu : le même « bureau vu d'en haut » qu'avant, mais avec la carte illustrée, le titre et le ruban 1840 du jeu, et une pancarte en bois comme bouton.

## Bloc 0 — Les images

| Élément | Fichier | Où |
|---|---|---|
| Sous-main en cuir vert, bord de bureau en bois compris | `accueil/sous_main.png` | existe (1672 × 941, 16:9), à étirer sur tout l'écran |
| Titre | `accueil/titre_hd.png` | existe (2036 × 706, fond transparent). Remplace `interface/titre.png`, trop petit pour l'accueil. |
| Ruban « 1840 » | `interface/ruban_1840.png` | existe |
| Carte | `carte/carte_1840.png` | existe (la carte de l'écran de jeu, sans trajets ni étiquettes) |
| Encrier, montre | `interface/deco/encrier.png`, `interface/deco/montre.png` | existent |

Chemins relatifs à `Resources/Provisoire/1840-illustre/`. Restent ceux de Melissa, dans `Resources/Melissa/accueil/sprites/` : les trois tickets tamponnés (`ticket-cavalier-tampon.png`, `ticket-diligence-tampon.png`, `ticket-train-tampon.png`) et `tasse.png`. Polices : Caveat (Bold, Regular) et IM FELL English Italic, dans `Melissa/accueil/polices/`.

**Ce qu'on retire de l'ancien accueil** : `carte-encre.png`, le titre écrit en Caveat, le bouton jaune « Ouvrir le guichet », le tampon « CRÉDITS » posé sur la tasse (`tampon-credits.png`) et le fond uni #D8D0BD.

## Bloc 1 — La disposition (référence 1920 × 1080)

Canvas Scaler : « Scale With Screen Size », 1920 × 1080. Positions = **centre** de l'élément, en pixels depuis le coin en haut à gauche. Rotation = Z dans Unity (positive = sens inverse des aiguilles d'une montre). Du fond vers le dessus :

| # | Élément | Taille affichée (px) | Centre | Rotation Z | Ombre |
|---|---|---|---|---|---|
| 1 | Sous-main | 1920 × 1080 | 960 ; 540 | 0° | — |
| 2 | Ticket cavalier | 440 × 166 | 1100 ; 135 | +8° | a |
| 3 | Carte, avec un bord crème de 8 px (**#F4E6C4**) et un trait de 3 px (**#2A1E14**) autour | 1076 × 618 (carte seule : 1060 × 602) | 628 ; 429 | −2° | b |
| 4 | Ticket diligence | 480 × 181 | 310 ; 890 | +5° | a |
| 5 | Ticket train | 460 × 173 | 810 ; 937 | −6° | a |
| 6 | Encrier | 200 × 127 | 1220 ; 883 | 0° | — |
| 7 | Montre | 200 × 128 | 1760 ; 134 | −12° | — |
| 8 | Tasse | 150 × 171 | 1775 ; 936 | 0° | — |
| 9 | Titre | 560 × 194 | 1540 ; 307 | 0° | c |
| 10 | Ruban « 1840 » (sur le coin bas-droit du titre) | 190 × 90 | 1765 ; 405 | +4° | — |
| 11 | Sous-titre | texte | 1540 ; 468 | 0° | — |
| 12 | Pancarte « Ouvrir le guichet » | 524 × 158 | 1540 ; 609 | +2° | d |
| 13 | Tampon « CRÉDITS » | ≈ 203 × 66 | 1411 ; 755 | +8° | — |
| 14 | Tampon « QUITTER » | ≈ 198 × 66 | 1671 ; 755 | −5° | — |

**Ombres** (nettes, sans flou, comme un papier posé) :
- a : 4 px à droite, 7 px vers le bas, noir à 25 % ;
- b : 6 px à droite, 9 px vers le bas, noir à 25 % ;
- c : 6 px vers le bas, noir à 30 % ;
- d : ombre pleine **#2A1608**, 7 px vers le bas.

## Bloc 2 — Les textes et la pancarte

| Élément | Texte | Police | Taille | Couleur |
|---|---|---|---|---|
| Sous-titre | Agence Vandermeulen · Bruxelles, 1840 | IM FELL English Italic | 30 px | **#F4E6C4** |
| Pancarte, ligne 1 | Ouvrir le guichet | Caveat Bold | 66 px | **#2A1E14** |
| Pancarte, ligne 2 | lundi 2 mars 1840 | Caveat Regular | 30 px | **#5A4A3A** |
| Tampon | CRÉDITS | Caveat Bold, espacement 3 px | 40 px | **#B3261E** (rouge) |
| Tampon | QUITTER | Caveat Bold, espacement 3 px | 40 px | **#F4E6C4** (crème) |

**La pancarte** est dessinée par le jeu (pas d'image) : fond **#EEDCB0**, bord 4 px **#4A2E18**, coins arrondis 8 px, un filet intérieur de 5 px **#DCC38E**, un rivet dans chaque coin (rond de 12 px **#B8862E**, bord 2 px **#5A3A14**, à 12 px des bords). Marges intérieures : 22 px en haut, 24 px en bas, 74 px à gauche et à droite ; 8 px entre les deux lignes ; textes centrés.

**Les tampons** : texte encadré d'un double trait de 4 px de la couleur du texte, coins arrondis 4 px, marges 4 px en haut et en bas, 18 px sur les côtés, opacité 80 %.

## Bloc 3 — Ce qui se passe

| Élément | Au survol | Au clic |
|---|---|---|
| Pancarte « Ouvrir le guichet » | elle monte de 10 px et se redresse (rotation 0°), en 0,2 s | lance la partie, comme le bouton actuel |
| Tampon « CRÉDITS » | opacité 100 % | ouvre le panneau des crédits qui existe déjà (texte dans le champ `credits` du JSON) |
| Tampon « QUITTER » | opacité 100 % | quitte le jeu. **Si le build est WebGL**, cacher ce tampon (on ne peut pas quitter une page web) et recentrer « CRÉDITS » sur 1540. |
| Tickets, carte, encrier, montre, tasse | rien | rien : c'est du décor. La tasse n'est pas cliquable ici. |

F5 (choix d'époque et de deck pour le développement) ne change pas.

## À la fin

- Une capture de l'accueil en 1920 × 1080, à comparer avec la maquette C1.
- Les tests existants restent verts.
- Un récap court. Ne pousse rien sans l'accord de Sophie.

---

## Les images de l'accueil

`accueil/sous_main.png` et `accueil/titre_hd.png` ont été générées par Sophie le 29 nov. (prompts dans `decisions-accueil-29-nov.md`) et rangées dans `Provisoire/1840-illustre/accueil/`. Le titre a été détouré (fond blanc rendu transparent).
