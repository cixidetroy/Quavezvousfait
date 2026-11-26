# Le bureau carbone — corrections après le playtest 1840 du 26 novembre (ce qui est codé)

*Répond à « corrections après le playtest 1840 du 26 novembre (pour le dev) ». Branche `proto-1840`. Les règles du jeu n'ont pas changé. Ce qui est marqué « proposé » attend la validation de Sophie.*

## 1. Bugs

| Point | Cause trouvée | Correction |
|---|---|---|
| **1.1 Les noms des villes clignotent** | Deux causes. Le jeu mesurait la largeur d'un nom en créant un texte « de mesure » puis en le détruisant. Ce texte restait affiché une image, d'où le fantôme décalé. De plus, tous les noms étaient effacés et réécrits à chaque image pendant la nuit. | La largeur se calcule sans créer de texte. Les noms ne sont réécrits que quand ils changent (surligné bleu, gris). Leur fond est opaque et couvre le nom dessiné par Melissa. |
| **1.2 La caisse ne correspond pas au registre** | Les frais ne sont ni comptés deux fois ni oubliés. Ce qui manquait dans le registre : **l'argent du matin** (+6 F par jour ouvert), et le **billet et les frais des voyageurs partis mais pas encore arrivés**. La caisse les reçoit dès le départ, le registre seulement à l'arrivée. Avec tes chiffres : 6 F + 6 F (mercredi matin) + 11 F (arrivées) = 23 F. Les 4 F restants viennent sans doute d'un voyageur parti mais pas encore arrivé (je n'ai pas ta partie pour le vérifier). | Chaque franc qui entre ou sort de la caisse passe par un journal. Sous « Arrivées au … », le registre ajoute le compte de la caisse : argent du matin, partis pas encore arrivés (billet − frais), primes, actions, achats, puis **Caisse : 27 F**. Le total tombe juste à tout moment. Un nouveau test le vérifie dans les trois époques. |
| **1.3 « Pas assez d'argent » avec 6 F dans la caisse** | La caisse affiche l'argent réel, et les frais du soir sont au crayon (règle du 24 nov.). Mais le contrôle utilise la caisse moins ces frais. | Sous les frais au crayon, le jeu écrit aussi « reste 2 F ». C'est le chiffre qu'utilise le contrôle. La règle ne change pas : les frais sont toujours encaissés le soir. |
| **1.4 L'atelier daté du vendredi** | Ce n'est pas un décalage. Le calendrier a changé le 26 nov., avec le code de 1960 : ligne le lundi, **atelier du deck le vendredi**. `decisions-22-nov.md` (jeudi) est donc périmé sur ce point. | Rien à corriger dans le code. À confirmer par Sophie : le vendredi reste-t-il le jour de l'atelier ? |
| **1.5 Le portrait du Dr Peeters** | Peeters était « homme au hasard ». La liste des hommes contient 3 dessins qui font jeunes (8 : salopette, 9 : col de chemise, 12 : pull vert). | Peeters a maintenant le portrait 11 (moustache, chemise et cravate). **À voir avec Sophie** : faut-il sortir 8, 9 et 12 de la liste « homme », pour qu'aucun adulte (notaire, capitaine…) ne tombe sur un visage d'enfant ? |

## 2. La carte

- **2.1 Des ronds** à la place des ovales, avec le même trait à la plume, une irrégularité légère et la même animation.
- **2.2 Les ronds ne touchent plus les noms.** Les noms sont écrits un peu plus bas (34 px sous la ville au lieu de 23). Les ronds sont un peu plus petits, et le cercle bleu du voyageur aussi quand on tient un ticket.
- **2.3 Les noms ne cachent plus les trajets.** C'est l'option proposée : le fond des noms passe **sous** les trajets posés et les véhicules, et le texte des noms passe au-dessus de tout. Les tronçons restent sous le fond des noms, sinon on ne lirait plus les noms qu'ils barrent.

## 3. Le guichet

- **3.1 Le tampon du prix (proposé)**. Au survol, un petit papier crème affiche « billet 4 F · bonus +7 F s'il arrive à l'heure », ou « billet 4 F · pas de bonus » s'il n'y a pas de bonus. Le texte se change en une ligne (`GameView.StampText`).
- **3.2 Le temps de voir le départ**. Après que le médaillon arrive sur le véhicule, il y a une pause de 1 s avant que le voyageur suivant entre. Un clic la passe. Elle se règle par `DepartPause` dans `GameView.cs`.
- **3.3 La main vide (proposé)**. Quand aucun ticket ni action ne reste à jouer, la tasse « Finir la journée » pulse doucement, sans texte.
- **3.4 D'où vient la Suie** :
  - Quand on tient un ticket qui fume, l'étiquette de la ville visée l'annonce : « arrive mardi soir · +2 Suie ».
  - Le soir, au départ, une tache « +2 » vole du véhicule jusqu'à la tache de suie près de la caisse, qui tressaute.
  - Une Suie qui arrive dans la main lâche un petit nuage de fumée.

## 4. Les écrans

- **4.1 Le registre** est plus lisible :
  - L'écriture est plus grosse, en gras (donc plus foncée), et les lignes sont plus hautes.
  - Le résultat (« À l'heure » en vert, « En retard » en rouge) est plus gros.
  - Le total de chaque ligne (« = +5 F ») est en gros, sous le détail billet / frais / bonus.
  - Un filet fin sépare les lignes.
- **4.2 De la nuit à l'atelier** :
  - Les arrivées de la nuit se montrent d'abord sur la carte. Puis l'écran s'assombrit, « Vendredi 6 mars 1840 · l'atelier » s'écrit au milieu, et l'atelier apparaît.
  - Les dates sont utilisées partout : aucun écran n'affiche « jour N ».
  - Le bouton « Pause · mardi » faisait passer le week-end et rouvrait le guichet le mardi suivant. Il s'appelle maintenant **« Rouvrir mardi 10 »**. Le soir d'avant l'atelier (1960, 2020), « Vers vendredi » devient « Vers l'atelier ».
- **4.3 L'atelier** prend le style du billet du soir :
  - le fond est l'écran de jeu flouté et assombri ;
  - en haut, une étiquette papier porte la date et « L'atelier du deck » ;
  - les boutons sont ceux du soir ;
  - « Épurer » montre le deck en petits tickets, qui grossissent au survol ;
  - les 3 billets sont plus grands, en éventail, et se redressent au survol ;
  - le deck est en bas à gauche, « Rouvrir mardi 10 » en bas à droite ;
  - les lignes à acheter sont à droite.

## 5. Pas codé, en attente de Sophie

- **Le bouton « Refuser »** : est-ce au guichet ou à l'atelier ? Rien n'est fait. Pour info, à l'atelier, on ne peut toujours pas passer l'ajout de carte.
- Les textes proposés (tampon, nuage de Suie, pulsation de la tasse) sont à valider.

## Tests

Un nouveau test de règles, `RegisterExplainsTheCash`, vérifie dans les 3 époques que les arrivées et le compte de la caisse du registre donnent la caisse, au jour 4, au jour 9 et à la fin. À la fin, il vérifie aussi que billets + frais + bonus de la caisse = total du registre.
