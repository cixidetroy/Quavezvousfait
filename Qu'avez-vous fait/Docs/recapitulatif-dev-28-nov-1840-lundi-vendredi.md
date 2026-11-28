# Le bureau carbone — 1840 : le lundi, le vendredi, l'argent et le deck modeste (récapitulatif du 28 nov. au soir)

## Les réponses de Sophie avant le code

- **Primes** : ce sont le bonus versé quand un voyageur arrive à l'heure (les cartes Prime étaient déjà coupées). Enlevées (`"sansPrimes": true`) : arriver à l'heure ne rapporte plus d'argent.
- **Raccourci** : −1 jour sur un tronçon de route (1 jour au moins).
- **Les cartes spéciales peuvent sortir au hasard** (Suie), comme les anciennes cartes action.
- **L'ancien atelier disparaît** (épurer, ajouter un ticket) ; une seule amélioration par ticket.
- **Bruxelles–Liège en train** devient la ligne du lundi de la semaine 2 (12 F), à la place de Gand–Lille.
- **Le billet du soir** reste tel quel.

## Ce qui est fait

| Bloc | Fait |
|---|---|
| Deck modeste | Tickets aux valeurs d'avant P6, le Messager revient ; deck : 2 messagers, 2 cavaliers, 2 malles-postes, 1 diligence, 1 voilier. Distances de P6 gardées. Repère `"reglage": "deck modeste, 28 nov."`. |
| 0. Primes | Enlevées (voir plus haut). |
| 1. L'argent | 15 F au départ (champ d'époque `argentDepart`). Caisse sur les écrans du lundi et du vendredi ; un achat trop cher est pâli, « il manque X F » au survol ; chaque achat a sa ligne au registre. |
| 2. Le lundi | La partie commence par le lundi. 2 objets au hasard (parmi ceux qu'on n'a pas) et la ligne de la semaine. Les 16 objets et leurs effets ; une étagère sous la fenêtre (6 places) ; survol : le nom ; Carnet, Chronomètre et Indicateur se cliquent puis un ticket ; la Pièce porte-bonheur : « pièce : relancer » sur un ticket tiré au hasard, le matin. Le Courrier de la veille : une fiche sur l'écran du billet du soir. |
| 2. Les lignes | Aucune n'existait sur son terrain : Gand–Ostende n'existait qu'en route et en rail, Gand–Lille qu'en route, Anvers–Ostende pas du tout. S1 Gand–Ostende par l'eau (3, 10 F), S2 Bruxelles–Liège en train (3, 12 F), S3 Anvers–Ostende par la mer (2, 10 F). Pas achetée, elle n'existe pas. Courbe automatique sur la carte illustrée. |
| 3. Le vendredi | À la place de l'atelier, chaque vendredi (le dernier aussi) : une carte spéciale, une amélioration (parmi celles qui s'appliquent au deck), le ramoneur (−1 Suie, 10 F). Après l'achat d'une amélioration, on clique le ticket. Macaron dans le coin du ticket ; sa propre case au casier. |
| 3. Cartes spéciales | Les 6, à usage unique (jouée, elle quitte le deck). Express, Billet de groupe, Raccourci, Réquisition, Charbon rationné : clic sur la carte, puis sur le véhicule d'un trajet du jour. Porte-voix et Ramoneur en carte désactivés (code gardé). Prix d'achat = le prix du tableau ; elles ne coûtent rien à jouer. |
| 4. Passage en 1960 | L'amélioration suit son ticket ; « Combustion améliorée » disparaît si le transport de 1960 ne fume pas. Les cartes spéciales non jouées passent telles quelles. La Suie retirée compte pour le monde. Les objets ne passent pas. |
| 5. Images | Chargées depuis `objets/`, `cartes/speciales/` (et `cartes/tickets/` pour Télégraphe et Express), `interface/macarons/`, `interface/lundi/fond_lundi.png`, `interface/vendredi/etabli.png`. Une image qui manque : une étiquette avec le nom. |
| 6. Robot | Jeu `argent` du simulateur (`sim.exe <json> argent`). |
| Tests | Tous verts : 92 de règles, 9 d'écran. 8 nouveaux (`LundiVendrediTests` : Harnais, Carnet, Express quitte le deck, macaron après une nuit, ramoneur, brosse et tiroir, lundi et 15 F, passage en 1960). Capture : `lundi-1-ecran`, `lundi-2-ligne-achetee`, `lundi-3-bureau-trois-objets`, `vendredi-0-fin-de-semaine`, `vendredi-1-ecran`, `vendredi-2-choisir-le-ticket`, `vendredi-3-ameliore`, `vendredi-4-casier-ticket-ameliore`. |

### Ce qui diffère du prompt (à vérifier)

- **Télégraphe** : le ticket qui rentre va **dans la main** (pendant la journée, le casier est fermé ; au casier, il n'aurait servi que le lendemain). C'est le véhicule qui reviendrait le plus tard qui rentre.
- **Courrier de la veille** : les fiches s'affichent sur l'écran du billet du soir.
- **Une amélioration achetée sans choisir de ticket** (en fermant l'atelier) va sur le premier ticket possible.

## Les chiffres du robot (150 parties par ligne, deck modeste, sans primes)

| | À l'heure | Bloqué | Suie finale | Dépensé | Reste à la fin | Jours où l'argent manque |
|---|---|---|---|---|---|---|
| Pressé, n'achète rien | 84 % | 27 % | 16,8 | – | 105 F | 0 |
| Pressé, achète | 80 % | 32 % | 17,0 | 89 F | 22 F | 0,9 |
| Soigneux, achète | 76 % | 37 % | 0,0 | 55 F | 17 F | 1,8 |
| Soigneux, achète, **avec les primes** | 80 % | 31 % | 0,0 | 75 F | 173 F | 0,4 |

- **Trésorerie au matin** (pressé) : 12 · 19 · 27 · 12 · 21 · 33 · 12 · 24 · 36 F ; le plus bas le premier mardi de chaque semaine (après le lundi). Soigneux : entre 11 et 26 F.
- **Premier lundi** : un achat possible dans 100 % des parties (15 F, les prix vont de 6 à 15 F).
- **Les plus achetés** — pressé : le ramoneur (100 %), Entretien optimisé, Vitesse améliorée, la ligne Anvers–Ostende, Combustion ; soigneux : Entretien optimisé (75 %), Capacité augmentée (72 %), la ligne Anvers–Ostende, Réquisition, Raccourci.
- **Achat dominant** : le ramoneur, pour le joueur pressé (toujours proposé, il l'achète chaque vendredi). Aucun objet ne domine : 2 objets sur 16 sortent chaque lundi.
- **Sans les primes, l'argent est serré** : le joueur qui achète finit à 17–22 F et manque parfois d'argent pour un ticket. Le soigneux gagne à peine plus qu'il ne dépense en frais (billets +92, frais −91). Avec les primes, il reste 173 F.
- Le robot ne joue pas les cartes spéciales ni les objets « une fois par jour » : il les achète seulement. Les chiffres sous-estiment donc ce qu'un joueur en tire.

Rien n'est poussé.
