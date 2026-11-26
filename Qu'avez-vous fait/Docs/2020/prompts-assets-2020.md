# Le bureau carbone — prompts pour les assets de 2020 (26 novembre 2026)

*Pour générer des images provisoires en attendant les dessins de Melissa. Chaque image provisoire va dans `images/provisoires-ia/…`, sous le nom de fichier indiqué ; Melissa redessinera sous le même nom. Les descriptions des personnages viennent de la V4.1 ; ce qui n'y est pas (âge, allure) est une proposition, marquée « proposé ».*

## Le bloc de style (à coller au début de chaque prompt)

> Illustration de jeu vidéo, style bande dessinée comics contemporain : trait noir épais et régulier, aplats de couleurs vives et saturées, ombres simples en un ton, léger tramage de points dans les ombres. Pas de texte, pas de logo, pas de filigrane. Même style pour toute la série.

Ajouter selon l'asset :
- **Portrait** : « Personnage en buste, de trois quarts, tourné vers la gauche (vers un guichet), regard vers le spectateur, fond blanc uni, image carrée, cadrage identique pour toute la série. »
- **Véhicule de carte** : « Petit véhicule vu de profil, tourné vers la droite, lisible en très petit (40 px), contour noir épais, fond transparent ou blanc uni, image carrée, sans décor. »
- **Décor** : « Format paysage 16:9. »

---

## 1. Portraits des voyageurs (38 images : 36 dossiers + 2 variantes de N04 ; 53 personnes)

Une image par dossier ; les groupes sont ensemble sur la même image. Si le jeu affiche chaque personne à part, générer une image par personne avec la même description. Les médaillons de la carte se découpent dans ces portraits (pas de prompt à part).

### Les 21 dossiers communs (`portraits-2020/`)

| Fichier | Prompt (après le bloc de style + « Portrait ») |
|---|---|
| `N01_elise_martens.png` | Une femme d'une quarantaine d'années (proposé), infirmière responsable d'un dispensaire de quartier, blouse claire sous un manteau, tient une chemise cartonnée avec un accord à signer, air décidé et un peu fatigué. |
| `N02_zoe_deroose.png` | Deux aides à domicile, Zoé et sa collègue, la trentaine (proposé), tenues de travail simples, l'une tient un téléphone avec une appli d'itinéraires, l'autre une feuille d'horaires imprimés annotée de prénoms au stylo. |
| `N03_anna_vandenberghe.png` | Une femme d'une cinquantaine d'années (proposé), serre contre elle une liasse de vieilles lettres nouées d'un ruban, expression mêlée d'espoir et d'appréhension. |
| `N04_idriss_delcourt.png` | Trois collègues d'un atelier industriel : Idriss, la cinquantaine (proposé), et deux ouvriers ; vêtements de travail propres « pour une réunion », Idriss tient un dossier épais avec une liste de postes dont certains sont rayés. |
| `N04_VI_idriss_delcourt.png` | Même image que N04 avec une quatrième personne : une représentante des salariés, badge syndical discret. |
| `N04_AH_idriss_delcourt.png` | Idriss seul, même tenue et même dossier. |
| `N05_maelle_moreau.png` | Une femme d'une quarantaine d'années (proposé), patronne d'un petit atelier, sacoche de travail en cuir d'où dépasse un coin de vieille banderole pliée, regard partagé. |
| `N06_sofia_luca_bellini.png` | Une sœur et un frère adultes, Sofia et Luca ; Sofia tient un dossier de donation, Luca porte dans ses bras une ancienne cloche de signalisation portuaire en laiton. |
| `N07_noemie_wouters.png` | Une femme d'une quarantaine d'années (proposé), cheffe d'équipe de recherche, veste sobre, tient un petit moteur prototype et une enveloppe officielle, l'air d'avoir pris une décision difficile. |
| `N08_claes_eleves.png` | Un instituteur, M. Claes, et deux élèves d'environ 10 ans ; les enfants poussent un petit véhicule à pédales bricolé avec un sac de pommes dessus, l'instituteur sourit. |
| `N09_hugo_lenoir_juliette_rolin.png` | Deux journalistes, Hugo et Juliette, la trentaine (proposé), carnet et ordinateur portable ; Juliette tient une carte de ville imprimée dont certains points sont masqués. |
| `N10_lina.png` | Lina, petite-fille du patron de l'agence, une vingtaine d'années (proposé), tient une vieille clef en laiton à son trousseau, expression pensive. Personnage important : visage expressif, tenue simple et moderne. |
| `N11_eva_janssens.png` | Une jeune femme qui a grandi à l'étranger, la trentaine (proposé), tient un plat couvert d'un torchon et un petit carnet de recette, sourire timide. |
| `N12_alba_conti_pere.png` | Une femme d'une trentaine d'années, Alba, et son père âgé en fauteuil roulant ; il tient un plan d'appartement, elle tient les poignées du fauteuil. |
| `N13_solene_milo.png` | Un couple de comédiens, Solène et Milo, la trentaine (proposé), tenues de scène bohèmes ; Milo tient un carnet de croquis de décor, Solène un texte annoté. |
| `N14_leo_louise_dewitte.png` | Un couple d'une soixantaine d'années (proposé), Léo et Louise, tenue de promenade, sac de plage en toile, air heureux et complice. |
| `N15_malo_de_smet.png` | Malo, 56 ans, artisan de marine, mains abîmées, bleu de travail, tient une petite caisse à outils et un cartable neuf, air un peu gêné et décidé. |
| `N16_agnes_dumont.png` | Une femme d'une cinquantaine d'années (proposé), riveraine, tient un plan de quartier où deux maisons sont entourées au feutre. |
| `N17_emile_morel.png` | Un homme d'une quarantaine d'années (proposé), petit chef d'entreprise de transport, chemise et veste, calepin couvert de prix barrés. |
| `N18_nadia_halleux.png` | Une femme d'une quarantaine d'années (proposé), élue ou urbaniste, tailleur sobre, porte-documents sous le bras, prête à parler en public. |
| `N19_ines_voss_pere.png` | Une femme d'une quarantaine d'années, Inès, et son père âgé mais droit, qui tient une vieille lettre pliée. |
| `N20_ada_baret.png` | Une femme d'une quarantaine d'années (proposé), propriétaire d'une vieille maison, tient une photo d'une chambre d'enfant au plafond ancien. |
| `N21_nina_bernard.png` | Une jeune femme d'une vingtaine d'années (proposé), tenue modeste, serre contre elle une housse de violon. |

### Les 9 dossiers exclusifs (`portraits-2020/`)

| Fichier | Prompt (après le bloc de style + « Portrait ») |
|---|---|
| `V01_adrien_jade.png` | Un père d'une quarantaine d'années, Adrien, badge d'entreprise accroché à la veste, et sa fille Jade, environ 8 ans (proposé), qui dessine une bougie sur le badge. Ambiance ville pressée. |
| `VE01_dario_vervaet.png` | Dario, 72 ans, ancien mécanicien de locomotive, casquette de cheminot, mains noircies, tient une clé plate et un carnet de croquis de pièces. |
| `PJ01_maya_pirard.png` | Une femme d'une trentaine d'années (proposé), forestière ou botaniste, tenue de terrain verte, carnet de terrain d'où tombe une feuille sèche. |
| `ES01_samira_frere.png` | Samira, adolescente (proposé), et son petit frère ; le frère tient un dessin de tomate avec un casque spatial ; tenues de voyage, petit sac à dos. |
| `MM01_felix_dujardin.png` | Un homme d'une cinquantaine d'années (proposé), chef d'entreprise aisé, costume impeccable, regarde l'heure sur son téléphone. |
| `EM01_nadir_leila.png` | Un jeune couple sur le point de se marier, Nadir et Leïla, la trentaine (proposé), habits de fête qui mêlent deux traditions, se tiennent la main. |
| `MV01_lotte_baret.png` | Une jeune femme d'une vingtaine d'années (proposé), fille de boulangère, tablier fariné sous un manteau, tient une liste d'horaires et une carte postale. |
| `AH01_noah_legrand.png` | Un jeune homme d'environ 18 ans (proposé), sac de voyage neuf, tient une petite carte locale et un grand atlas. |
| `ST01_iris_fontaine.png` | Une adolescente d'une quinzaine d'années (proposé), teint pâle de quelqu'un qui vit sous terre, tient une feuille grise avec un carré bleu dessiné. |

### Les 3 dossiers des mondes partagés et les 3 d'origine (`portraits-2020/`)

| Fichier | Prompt (après le bloc de style + « Portrait ») |
|---|---|
| `PJ02_naima_vermeulen.png` | Une agricultrice d'une quarantaine d'années (proposé), tenue de travail, tient une pomme grignotée. |
| `ES02_tara_wouters.png` | Une scientifique d'une trentaine d'années (proposé), badge de mission spatiale, tient une tablette montrant une image de roche. |
| `MV02_mina_claessens.png` | Trois danseuses et danseurs (Mina, sa tante et une troisième personne), tenues de danse traditionnelle revisitée, comptent des pas en silence. |
| `OA_elsa_hubert.png` | Une femme d'une quarantaine d'années (proposé), formatrice technique, bleu de travail propre, tient une photo d'une vieille chaudière industrielle. |
| `OB_sarah_lievens.png` | Une femme d'une trentaine d'années (proposé), voyageuse professionnelle, valise cabine, tient une boîte de biscuits de Bruxelles. |
| `OC_maud_hardy.png` | Une femme d'une trentaine d'années (proposé), tient un plan de logement où une porte est dessinée au crayon. |

---

## 2. Véhicules sur la carte (29 images, `vehicules-carte/`)

Après le bloc de style + « Véhicule de carte » : « Le même véhicule que sur son ticket : » + la description.

**2020** (`vehicules-carte/2020/`) : `velo` (vélo de ville rouge à panier) · `autocar` (autocar moderne orange) · `train` (rame rouge et crème) · `capsule_express` (capsule blanche et orange dans un tube transparent) · `trottinette` (trottinette électrique rouge) · `draisine` (draisine jaune à pédales sur rail) · `vieille_voiture` (voiture des années 1960 rafistolée, bagages sur le toit) · `train_hydrogene` (rame blanche et verte « H2 ») · `voilier_cargo` (voilier vert chargé de caisses) · `navette_lunaire` (module lunaire blanc et rouge) · `monorail` (rame jaune et turquoise sur poutre) · `jet_prive` (petit jet d'affaires blanc) · `avion_low_cost` (avion de ligne blanc et rose) · `train_de_nuit_europeen` (voitures bleu nuit aux étoiles européennes) · `tram_transfrontalier` (tram blanc et vert) · `bateau_a_vapeur` (vapeur à roues à aubes) · `train_a_vapeur` (locomotive à vapeur verte et noire) · `velo_cargo` (vélo-cargo bleu à caisse en bois) · `carriole` (cheval brun et carriole de foin) · `metro` (rame de métro jaune et grise) · `ascenseur` (cabine d'ascenseur de mine grise et jaune).

**1960**, seulement s'ils ne sont pas déjà faits (`vehicules-carte/1960/`) : `autocar` (autocar bleu et crème des années 1950) · `voiture` (berline jaune des années 1950) · `velo` (vélo de dame vert) · `car_ferry` (car-ferry blanc et bleu, cheminée jaune) · `train_electrique` (automotrice verte et crème) · `train_de_nuit` (voitures-lits bleu nuit) · `avion` (avion de ligne blanc et bleu) · `tram_vicinal` (tram rouge et crème). Pour 1960, remplacer « comics » par « ligne claire » dans le bloc de style.

---

## 3. Le bureau en 2020 (`decor-2020/`)

| Fichier | Prompt (après le bloc de style + « Décor ») |
|---|---|
| `fond_2020.png` | Fond uni jaune vif (#FFDE28) avec une trame de gros points orange (#FF9628) façon comics, sans aucun objet, pour servir de fond d'écran. |
| `comptoir_2020.png` | Le comptoir d'une petite agence de voyage familiale à Bruxelles en 2020, vu de face, du côté de l'employé : plateau en bois clair un peu usé, écran d'ordinateur, présentoir de dépliants, mais aussi quelques objets anciens gardés depuis 1840 (une vieille clef, un tampon encreur). Bande horizontale, sans personnage. |
| `panneau_epoque_2020.png` | Petit panneau ou écriteau posé sur un comptoir, cadre vide pour y écrire l'année, style comics. |

### Derrière la vitre : un élément par monde (`decor-2020/vitre/`)

Ce qu'on voit par la vitrine de l'agence. Après le bloc de style + « Décor » : « Vue à travers la vitrine d'une agence de voyage, rue de Bruxelles en 2020, » + :

| Fichier | Fin du prompt |
|---|---|
| `vitre_VI.png` | dans une ville qui ne s'arrête jamais : tours, écrans publicitaires, capsules express qui filent dans des tubes, foule pressée, lumières allumées en plein jour. |
| `vitre_VE.png` | dans une ville où l'on a démonté beaucoup d'infrastructures : la pile d'un ancien pont, des rails rouillés envahis d'herbe, une draisine, calme et un peu vide, sans misère. |
| `vitre_PJ.png` | dans une ville devenue jardin : arbres partout, potagers sur les trottoirs, vélos-cargos, un train à hydrogène au loin, oiseaux. |
| `vitre_ES.png` | à l'ère spatiale : la rue est normale mais le ciel est traversé par un monorail, et au loin une rampe de lancement avec une fusée ; la Lune bien visible. |
| `vitre_MM.png` | dans une ville où tout s'achète : enseignes de marques inventées sans texte lisible, péage automatique, voitures de luxe et livreurs pressés côte à côte. |
| `vitre_EM.png` | dans une Europe mosaïque : panneaux de signalisation en plusieurs alphabets (sans texte lisible), drapeaux variés inventés, tram transfrontalier, marché animé. |
| `vitre_MV.png` | dans une ville devenue musée vivant : façades anciennes parfaitement restaurées, groupe de touristes avec un guide, un bateau à vapeur sur le canal, habitants qui travaillent au milieu. |
| `vitre_AH.png` | dans une autarcie heureuse : petite place de village dans la ville, carriole à cheval, vélo-cargo, voisins qui se parlent, tout est proche et calme. |
| `vitre_ST.png` | sous terre : la « vitrine » donne sur une grande galerie souterraine éclairée par des lampes, quais de métro, ascenseurs, pas de ciel, plantes sous lumière artificielle. |

---

## 4. Cartes qui ne sont pas des transports (`tickets-2020/`)

Même gabarit que les tickets de transport : ticket dentelé, talon vierge à gauche, illustration à droite. Couleur du cadre proposée, à valider.

| Fichier | Prompt (après le bloc de style) |
|---|---|
| `suie.png` | Ticket dentelé au cadre gris anthracite, talon vierge à gauche ; à droite, une grosse tache de suie noire qui déborde un peu, avec des volutes de fumée, sur fond de ciel jaune sale. |
| `prime.png` | Ticket dentelé au cadre doré, talon vierge à gauche ; à droite, une enveloppe de prime d'où dépassent des billets, avec une petite étoile brillante. |

Les cartes d'action de 2020 : **pas de prompt**, leurs noms et effets ne sont pas décidés.

---

## 5. Les écrans (`ecrans-2020/`)

### Transition de 1960 à 2020 (9 images)

Après le bloc de style + « Décor » : « Illustration plein écran annonçant l'arrivée en 2020, même façade d'agence de voyage à Bruxelles que dans les autres époques, vue de la rue, » + la même fin que la vitre du monde (section 3). Fichiers `transition_VI.png` … `transition_ST.png`. Pour PJ, ES et MV, l'origine (A, B ou C) ne change qu'une phrase de texte, pas l'image.

### Épilogue

| Fichier | Prompt (après le bloc de style + « Décor ») |
|---|---|
| `epilogue_lina_cooperative.png` | Lina et une ancienne cliente devant l'agence, une clef passe de main en main, ambiance de début. |
| `epilogue_lina_seule.png` | Lina seule derrière le comptoir de l'agence, tôt le matin, une pancarte « fermé » retournée sur un jour de la semaine (sans texte lisible). |
| `epilogue_lina_vente.png` | Lina sur le trottoir regarde l'agence avec une nouvelle enseigne (sans texte lisible), la vieille clef dans sa main. |
| `epilogue_lina_renoncement.png` | Lina avec un sac de voyage s'éloigne dans la rue, l'agence derrière elle, lumière douce. |
| `epilogue_corridor.png` | Une seule image neutre pour les 8 conclusions : une salle de conseil municipal avec un grand plan de liaison étalé sur la table, chaises vides. Le texte de la conclusion s'affiche par-dessus. |
| `bilan_fond.png` | Fond pour l'écran de bilan : le registre de l'agence ouvert sur un comptoir, pages vierges (le texte est écrit par le jeu). |

---

## Pas encore de prompt (décision à prendre d'abord)

- **La carte de 2020** (fond, colonie lunaire, niveaux de Sous terre) : attend la décision sur la carte.
- **Les objets du guichet en 2020** (lettre, bordereau, calendrier, registre, pancartes) : une version par époque ou la même pour les trois ?
- **Le style des tronçons espace et galerie** : probablement dessinés par le code ; à voir avec le dev.
- **Les cartes d'action et les événements du vendredi** de 2020.
