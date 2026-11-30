param([string]$Root)
# Fabrique l'époque 2020 de bureau-carbone-v0.json à partir de :
#  - Docs/2020/Le_Bureau_Carbone_2020_v4_1.md (fait foi : les 36 dossiers, le corridor) ;
#  - Docs/2020/transports-2020.json (les 21 transports, les terrains, le passage du deck 1960 -> 2020) ;
#  - gen2020-textes.json (textes écrits pour le jeu : intros, échos, variantes de jeu, noms du corridor) ;
#  - l'époque 1960 déjà dans le JSON du jeu (carte de base, actions, decks de 1960).
#  - Docs/2020/reseaux_2020.json (fait foi : les rôles et les tronçons de chaque monde), carte_coords_2020.json (noms et positions
#    des lieux), textes_2020_lieux.json (les textes réécrits avec les lieux du monde) ; 30 nov. 2026.
# Usage : powershell -File Outils\2020\gen2020.ps1 -Root <dossier du projet Unity>   (lancer gen1960.ps1 avant, s'il a changé)
# Pas d'apostrophe typographique dans ce fichier : PowerShell 5.1 la lit comme un guillemet.
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$gamePath = Join-Path $Root 'Assets\BureauCarbone\Resources\bureau-carbone-v0.json'
$d = [IO.File]::ReadAllText($gamePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$src = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\transports-2020.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$TX = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'gen2020-textes.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$md = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\Le_Bureau_Carbone_2020_v4_1.md'), [Text.Encoding]::UTF8) -split "`r?`n"
$RES = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\reseaux_2020.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$POS = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\carte_coords_2020.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$LIEUX = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\textes_2020_lieux.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
function Clone-Obj($o) { return ($o | ConvertTo-Json -Depth 30 | ConvertFrom-Json) }

# ---------------------------------------------------------------- les améliorations A et B de chaque carte (les chiffres et la rareté
# viennent de transports-2020.json, choisis le 30 nov. ; à tester)
$AMELIO = @{
    velo = @('vitesse', 'places'); autocar = @('vitesse', 'fumee'); train = @('places', 'cout'); capsule_express = @('places', 'cout')
    trottinette = @('vitesse', 'places'); draisine = @('vitesse', 'places'); vieille_voiture = @('fumee', 'places'); train_hydrogene = @('vitesse', 'cout')
    voilier_cargo = @('vitesse', 'places'); navette_lunaire = @('fumee', 'cout'); monorail = @('places', 'cout'); jet_prive = @('fumee', 'cout')
    avion_low_cost = @('fumee', 'places'); train_de_nuit_europeen = @('vitesse', 'cout'); tram_transfrontalier = @('vitesse', 'places')
    bateau_a_vapeur = @('fumee', 'vitesse'); train_a_vapeur = @('fumee', 'vitesse'); velo_cargo = @('vitesse', 'places'); carriole = @('vitesse', 'places')
    metro = @('places', 'cout'); ascenseur = @('vitesse', 'places')
}
# Billet (les billets de 2020 ne sont pas fixés un par un, sauf N10 et N21 : 0 F) : 3 F par place, comme 1960 (30 nov. : les robots
# mesuraient 2020 deux fois moins payé que 1960 à 2 F ; à 3 F, 64 à 86 F de billets par partie, comme 1960)
$billetParPlace = 3
# Le véhicule posé en haut de la pioche le lundi de la semaine 1, avec la ligne de ce lundi (règle de ES étendue aux 9 mondes)
$dessus = @{ VI = 'capsule_express'; VE = 'train'; PJ = 'train_hydrogene'; ES = 'navette_lunaire'; MM = 'avion_low_cost'; EM = 'train'; MV = 'train_a_vapeur'; AH = 'train'; ST = 'metro' }
# Les lignes des lundis 2 et 3 : à acheter, au prix des lignes du lundi de 1960
$prixLundi = @{ 2 = 12; 3 = 18 }
# Deux tracés à bomber à la main (ils frôlent un autre lieu) : monde, a, b (rôles), courbe
$bombes = @(@('EM', 'lil', 'lon', 0.32), @('MM', 'lie', 'lon', 0.3))

$terrain = @{ route = 'road'; rail = 'rail'; eau = 'sea'; air = 'air'; tram = 'tram'; espace = 'space'; galerie = 'gallery' }
$suffix = @{ road = 'r'; rail = 't'; sea = 's'; air = 'a'; tram = 'm'; space = 'e'; gallery = 'g' }
$key1960 = @{ autocar = 'autocar'; voiture = 'voiture'; velo = 'velo'; car_ferry = 'carferry'; train_electrique = 'trainelec'; train_de_nuit = 'trainnuit'; avion = 'avion'; tram_vicinal = 'tram' }
$foreign = @('lil', 'par', 'lon')
$worlds = @('VI', 'VE', 'PJ', 'ES', 'MM', 'EM', 'MV', 'AH', 'ST')
$origines = @{ VI = 'A'; VE = 'A'; PJ = 'A|C'; ES = 'A|B'; MM = 'B'; EM = 'B'; MV = 'B|C'; AH = 'C'; ST = 'C' }
$exclusif = @{ VI = 'V01'; VE = 'VE01'; PJ = 'PJ01'; ES = 'ES01'; MM = 'MM01'; EM = 'EM01'; MV = 'MV01'; AH = 'AH01'; ST = 'ST01' }
$partage = @{ PJ = 'PJ02'; ES = 'ES02'; MV = 'MV02' }
$origineDossier = @{ A = 'OA'; B = 'OB'; C = 'OC' }
$visage = @{ N01='f';N02='f';N03='f';N04='m';N05='f';N06='f';N07='f';N08='m';N09='m';N10='f';N11='f';N12='f';N13='f';N14='m';N15='m';N16='f';N17='m';N18='f';N19='f';N20='f';N21='f'
    V01='m';VE01='m';PJ01='f';ES01='f';MM01='m';EM01='m';MV01='f';AH01='m';ST01='f';PJ02='f';ES02='f';MV02='f';OA='f';OB='f';OC='f' }

# ---------------------------------------------------------------- les fiches de la V4.1
function Get-City($s) {
    $u = $s.ToUpperInvariant()
    if ($u.Contains('LUNAIRE')) { return 'lun' }
    if ($u.Contains('SORTIE')) { return 'ost' }   # 30 nov. : la sortie extérieure est le Port d'en haut (ost)
    foreach ($p in @(@('GAND','gan'), @('NAMUR','nam'), @('ANVERS','anv'), @('OSTENDE','ost'), @('PARIS','par'), @('LILLE','lil'), @('LONDRES','lon'), @('BRUXELLES','bru'))) { if ($u.Contains($p[0])) { return $p[1] } }
    if ($u -match 'LI.GE') { return 'lie' }
    return $null
}
$fiches = @{}
$cur = $null
$dash = [string][char]0x2014
foreach ($line in $md) {
    if ($line -match ('^### (\S+) ' + $dash + ' (.+?) · (.+)$')) { $cur = @{ id = $Matches[1]; qui = $Matches[2]; titre = $Matches[3]; head = $null }; $fiches[$cur.id] = $cur; continue }
    if ($line -match '^##') { $cur = $null; continue }
    if ($cur -eq $null) { continue }
    if ($cur.head -eq $null -and $line -match '^\*\*(.+)\*\*$') { $cur.head = $Matches[1]; continue }
    if ($line -match '^\*\*([^*]+?)\.\*\* (.*)$') {
        $k = $Matches[1]; $v = $Matches[2].Trim()
        $norm = $k.Normalize([Text.NormalizationForm]::FormD) -replace '\p{Mn}', ''
        switch -regex ($norm) {
            '^GUICHET$' { $cur.replique = ($v -replace '^«\s*', '' -replace '\s*»$', '') }
            '^A TEMPS$' { $cur.ok = $v }
            '^EN RETARD$' { $cur.retard = $v }
            '^MAUVAISE VILLE$' { $cur.mv = $v }
            '^REFUS$' { $cur.refus = $v }
            '^BANC$' { $cur.banc = $v }
            '^MEMOIRE ([ABC])$' { $cur['mem' + $Matches[1]] = $v }
        }
        # la V4.1 met parfois deux mémoires sur la même ligne : « **MÉMOIRE A.** ... **MÉMOIRE B.** ... »
        if ($norm -match '^MEMOIRE ([ABC])$' -and $v -match '^(.*?)\s*\*\*M.MOIRE ([ABC])\.\*\* (.*)$') { $cur['mem' + $Matches[2]] = $Matches[3].Trim(); $cur['mem' + ($norm.Substring(8))] = $Matches[1].Trim() }
    }
}
function Get-Head($f) {
    $parts = $f.head -split ' · '
    $r = @{ ville = $null; places = 0; fenetre = 0; bonus = 0; billet = -1 }
    for ($i = 0; $i -lt $parts.Count; $i++) {
        $p = $parts[$i]
        if ($p -match '^(\d+) places?$') { $r.places = [int]$Matches[1]; if ($i -gt 0) { $r.ville = Get-City $parts[$i - 1] } }
        elseif ($p -match '^fen.tre (\d+)$') { $r.fenetre = [int]$Matches[1] }
        elseif ($p -match '^bonus (\d+) F$') { $r.bonus = [int]$Matches[1] }
        elseif ($p -match '^billet (\d+) F$') { $r.billet = [int]$Matches[1] }
    }
    if (-not $r.ville -or $r.places -le 0 -or $r.fenetre -le 0) { throw ('fiche ' + $f.id + ' : en-tete illisible : ' + $f.head) }
    return $r
}

# ---------------------------------------------------------------- les transports
$transports = @()
foreach ($p in $src.transports_2020.PSObject.Properties) {
    $k = $p.Name; $t = $p.Value; $am = $AMELIO[$k]
    if ($am -eq $null -or $t.vitesse -eq $null) { throw "chiffres ou améliorations manquants pour $k" }
    $transports += [ordered]@{ cle = $k; nom = $t.nom; type = $terrain[$t.terrain]; vitesse = [int]$t.vitesse; places = [int]$t.places; cout = [int]$t.cout; fumee = [int]$t.fumee; comptoir = 0
        rarete = $t.rarete; ameliorationA = $am[0]; ameliorationB = $am[1]; image = $k }
}

# ---------------------------------------------------------------- les lieux et le réseau de chaque monde (30 nov.) : ils remplacent ceux
# de l'époque (reseauPropre) ; les clés de ville gardent le rôle de la V4.1 (bru, lie, gan...), seuls le nom et la position changent.
# Le réseau de 2020 repart de zéro : rien de 1960 ne passe (lignesRepartent).
$e60 = $d.epoques | Where-Object { $_.id -eq '1960' }
$e40 = $d.epoques | Where-Object { $_.id -eq '1840' }
$roleKey = @{ bxl = 'bru' }
function New-World-Net($w) {
    $lw = $w.ToLowerInvariant()
    $net = $RES.mondes.$lw; $pos = $POS.mondes.$lw
    if ($net -eq $null -or $pos -eq $null) { throw "réseau ou positions manquants pour $w" }
    $key = @{}   # id du lieu -> clé de rôle
    foreach ($p in $net.roles.PSObject.Properties) {
        if ($p.Name -eq 'sor') { continue }   # ST : la sortie extérieure et le Port d'en haut ne font qu'un lieu (ost)
        $k = $roleKey[$p.Name]; if (-not $k) { $k = $p.Name }
        $key[$p.Value] = $k
    }
    $vs = @()
    foreach ($l in $pos.lieux) {
        $k = $key[$l.id]; if (-not $k) { Write-Warning "$w : le lieu $($l.id) n'a pas de rôle"; continue }
        $b = $e40.villes | Where-Object { $_.cle -eq $k } | Select-Object -First 1
        if ($b -eq $null) { $b = $e40.villes | Where-Object { $_.cle -eq 'lon' } | Select-Object -First 1 }
        $c = Clone-Obj $b
        $c.cle = $k; $c.nom = $l.nom
        $c | Add-Member -NotePropertyName xIllustre -NotePropertyValue ([Math]::Round([double]$l.x / 1672, 4)) -Force
        $c | Add-Member -NotePropertyName yIllustre -NotePropertyValue ([Math]::Round([double]$l.y / 941, 4)) -Force
        $c | Add-Member -NotePropertyName monument -NotePropertyValue '' -Force
        $c | Add-Member -NotePropertyName etranger -NotePropertyValue ($foreign -contains $k) -Force
        $vs += $c
    }
    $ts = @()
    foreach ($t in $net.troncons) {
        $ka = $key[$t.a]; $kb = $key[$t.b]
        if (-not $ka -or -not $kb) { Write-Warning "$w : tronçon $($t.a)-$($t.b) : lieu inconnu"; continue }
        $type = $terrain[$t.terrain]; $sfx = $suffix[$type]
        $l = [int]$t.lundi; $lundi = 0; $achat = 0; $prix = 0
        if ($l -eq 1) { $lundi = 1 } elseif ($l -ge 2) { $achat = $l; $prix = $prixLundi[$l] }
        $ts += [ordered]@{ cle = "$ka-$kb-$sfx"; a = $ka; b = $kb; type = $type; longueur = [int]$t.longueur; decalage = 0; courbe = 0.0; points = @();
            amelioration = $prix; lundi = $lundi; lundiAchat = $achat }
    }
    # deux tronçons entre les mêmes lieux (route + rail...) : des courbes opposées, pour qu'ils restent distincts
    $bends = @(0.14, -0.14, 0.27, -0.27)
    foreach ($g in ($ts | Group-Object { (@($_.a, $_.b) | Sort-Object) -join '|' })) {
        if ($g.Count -lt 2) { continue }
        $i = 0; foreach ($t in $g.Group) { $t.courbe = $bends[[Math]::Min($i, 3)]; $i++ }
    }
    foreach ($bo in $bombes) {
        if ($bo[0] -ne $w) { continue }
        foreach ($t in $ts) { if (($t.a -eq $bo[1] -and $t.b -eq $bo[2]) -or ($t.a -eq $bo[2] -and $t.b -eq $bo[1])) { $t.courbe = $bo[3] } }
    }
    return @{ villes = $vs; troncons = $ts; noms = $key }
}
# Le nom d'un lieu de 2020, pour l'arc (« Le corridor de la Fonderie ») : sans ce qui suit « · »
function Of-Place($nom) {
    $n = ($nom -split ' · ')[0]
    if ($n.StartsWith('La ')) { return 'de la ' + $n.Substring(3) }
    if ($n.StartsWith('Le ')) { return 'du ' + $n.Substring(3) }
    if ($n.StartsWith('Les ')) { return 'des ' + $n.Substring(4) }
    return 'de ' + $n
}

# Le nom des villes de 1840 remplacé par celui du monde de 1960 (pour les échos de 1960), en un seul passage.
function Rename-Places($text, $map) {
    if ([string]::IsNullOrEmpty($text) -or $map.Count -eq 0) { return $text }
    $keys = @($map.Keys | Sort-Object { -$_.Length })
    $pat = '(?<![\p{L}])(' + (($keys | ForEach-Object { [regex]::Escape($_) }) -join '|') + ')(?![\p{L}])'
    return [regex]::Replace($text, $pat, { param($mm) $map[$mm.Value] })
}
$echoMap = @{}
foreach ($m in $e60.mondes) {
    $map = @{}
    foreach ($v in $m.villes) { $b = $e40.villes | Where-Object { $_.cle -eq $v.cle } | Select-Object -First 1; if ($b -ne $null -and $b.nom -ne $v.nom) { $map[$b.nom] = $v.nom } }
    $echoMap[$m.id] = $map
}

# ---------------------------------------------------------------- un dossier pour un monde
function New-Cas($id, $w) {
    $f = $fiches[$id]; if ($f -eq $null) { throw "fiche $id introuvable" }
    foreach ($need in @('replique', 'ok', 'retard', 'mv', 'refus', 'banc')) { if (-not $f[$need]) { throw "fiche $id : $need manquant" } }
    $h = Get-Head $f
    $rep = $f.replique; $mv = $f.mv; $ville = $h.ville; $places = $h.places; $fen = $h.fenetre; $first = $false
    $var = $TX.variantes.$id
    $lx = $LIEUX.mondes.($w.ToLowerInvariant()).$id
    if ($lx -ne $null) { if ($lx.GUICHET) { $rep = ($lx.GUICHET -replace '^\W*«\s*', '' -replace '\s*»\W*$', '').Trim() }; if ($lx.'MAUVAISE VILLE') { $mv = $lx.'MAUVAISE VILLE' } }
    if ($var -ne $null -and $var.$w -ne $null) {
        $o = $var.$w
        if ($o.ville) { $ville = $o.ville }
        if ($o.places) { $places = [int]$o.places }
        if ($o.fenetre) { $fen = [int]$o.fenetre }
        if ($o.premierJour) { $first = $true }
        foreach ($r in @($o.remplacer)) { if ($r -eq $null) { continue }; if ($r[0] -eq 'replique') { $rep = $rep.Replace($r[1], $r[2]) } else { $mv = $mv.Replace($r[1], $r[2]) } }
    }
    $billet = $places * $billetParPlace; if ($h.billet -ge 0) { $billet = $h.billet }
    $q = [string][char]0x2019
    $rep = $rep.Replace("'", $q); $mv = $mv.Replace("'", $q)
    $ctx = ''; if ($id -eq 'N10' -and $TX.lina.$w) { $ctx = $TX.lina.$w }
    $par = @()
    foreach ($o in @('A', 'B', 'C')) {
        $t = $f['mem' + $o]; $x = $TX.origines.$id; if ($x -ne $null -and $x.$o) { $t = $x.$o }
        if ($t) { $par += [ordered]@{ origine = $o; texte = $t.Replace("'", $q) } }
    }
    $echos = @(); foreach ($e in @($TX.echos.$id)) { if ($e -ne $null) {
        # 30 nov. : une ville de 1960 dépend du monde de 1960 où le dossier a eu lieu (l'origine A, B, C)
        if ($e.si.StartsWith('1960:') -and -not $e.origine) {
            $t0 = $e.texte; $diff = $false
            foreach ($o in @('A', 'B', 'C')) { if ((Rename-Places $t0 $echoMap[$o]) -ne $t0) { $diff = $true } }
            if ($diff) { foreach ($o in @('A', 'B', 'C')) { $echos += [ordered]@{ si = $e.si; issue = $e.issue; texte = (Rename-Places $t0 $echoMap[$o]); origine = $o } }; continue }
        }
        $echos += [ordered]@{ si = $e.si; issue = $e.issue; texte = $e.texte; origine = [string]$e.origine } } }
    return [ordered]@{
        cle = $id; id = $id; qui = $f.qui.Replace("'", $q); metier = ''; fil = ''; variante = ''; requiert = ''
        ville = $ville; arc = ''; jour = 1; apres = ''; semaine = 0; avecUrgence = $false
        semaineMin = 0; premierJour = $first; signature = ''; contexte = $ctx
        jourImpose = 0; obligatoire = $false; origine = ''; parOrigine = $par; echos = $echos
        places = $places; fenetre = $fen; delai = 0; prime = $h.bonus; billet = $billet; etranger = ($foreign -contains $ville)
        replique = $rep; texteOk = $f.ok.Replace("'", $q); texteKo = $f.retard.Replace("'", $q); texteRetard = $f.retard.Replace("'", $q)
        texteMauvaiseVille = $mv; texteRefus = $f.refus.Replace("'", $q); texteBanc = $f.banc.Replace("'", $q)
        echo1960 = ''; provisoire = ''; visage = $visage[$id]; portrait = $(if ($id -eq 'N10') { 'perso/lina' } else { '' })
    }
}

# ---------------------------------------------------------------- le corridor (V4.1, section 05) : 8 lignes, les plus complètes d'abord
$rows = @{}
foreach ($line in $md) { if ($line -match '^\| ([01]) \| ([01]) \| ([01]) \| (.+?) \|$') { $rows[$Matches[1] + $Matches[2] + $Matches[3]] = $Matches[4].Trim() } }
if ($rows.Count -ne 8) { throw ('corridor : ' + $rows.Count + ' lignes lues au lieu de 8') }
$etats = @()
foreach ($k in @('111', '110', '101', '011', '100', '010', '001', '000')) {
    $ids = @(); if ($k[0] -eq '1') { $ids += 'N16' }; if ($k[1] -eq '1') { $ids += 'N17' }; if ($k[2] -eq '1') { $ids += 'N18' }
    $etats += [ordered]@{ nom = $TX.corridor.etats.$k; aTemps = ($ids -join '|'); texte = $rows[$k].Replace("'", [string][char]0x2019) }
}

# ---------------------------------------------------------------- les 9 mondes
$deck60 = @{}; foreach ($m in $e60.mondes) { $deck60[$m.id] = $m.deck.cartes }
$mondes = @()
foreach ($w in $worlds) {
    $tw = $TX.mondes.$w
    $cartes = @($src.transports_2020.PSObject.Properties | Where-Object { $_.Value.mondes -contains $w } | ForEach-Object { $_.Name })
    $corr = @()
    foreach ($o in ($origines[$w] -split '\|')) {
        foreach ($p in $src.passage_deck_1960_2020.$o.$w.PSObject.Properties) { $corr += [ordered]@{ de = $key1960[$p.Name]; vers = $p.Value; origine = $o } }
    }
    # le deck de départ, pour une partie qui commence en 2020 : le deck « Le bureau » de 1960 de la première origine, passé en 2020
    $o1 = ($origines[$w] -split '\|')[0]
    $dk = @(); foreach ($k in $deck60[$o1]) { $x = ($corr | Where-Object { $_.de -eq $k -and $_.origine -eq $o1 } | Select-Object -First 1); if ($x) { $dk += $x.vers } else { $dk += $k } }
    $deck = [ordered]@{ nom = 'Le bureau'; description = ('Le deck « Le bureau », passé en 2020 (' + $tw.nom + ', depuis ' + $o1 + ').'); provisoire = $false; cartes = $dk }
    $net = New-World-Net $w
    $cas = @()
    for ($i = 1; $i -le 21; $i++) {
        $c = New-Cas ('N{0:D2}' -f $i) $w
        if ($c.id -eq 'N16' -or $c.id -eq 'N17') { $c.semaine = 2 }
        if ($c.id -eq 'N18') { $c.semaine = 3 }
        if ($c.id -eq 'N10') { $c.jourImpose = 9 }
        # 30 nov. : en ST, N08 et N18 vont au Niveau administratif (lie), qui existe maintenant
        if ($w -eq 'ST' -and ($c.id -eq 'N08' -or $c.id -eq 'N18')) { $c.ville = 'lie' }
        $cas += $c
    }
    $c = New-Cas $exclusif[$w] $w; $c.premierJour = $true; $cas += $c
    if ($partage[$w]) { $c = New-Cas $partage[$w] $w; $c.obligatoire = $true; $cas += $c }
    foreach ($o in ($origines[$w] -split '\|')) { $c = New-Cas $origineDossier[$o] $w; $c.obligatoire = $true; $c.origine = $o; $cas += $c }
    $top = $dessus[$w]
    # 30 nov. : l'arc porte le nom du lieu « lie » du monde (« Le corridor de la Fonderie ») ; ailleurs, Liège
    $lieNom = ($net.villes | Where-Object { $_.cle -eq 'lie' } | Select-Object -First 1).nom
    $arcNom = $TX.corridor.nom; if (@('VI', 'PJ', 'AH', 'ST') -contains $w -and $lieNom) { $arcNom = 'Le corridor ' + (Of-Place $lieNom) }
    $arc = [ordered]@{ cle = 'corridor'; nom = $arcNom; etats = $etats }
    $mondes += [ordered]@{ cle = $w; id = $w; nom = $tw.nom; intro = $tw.intro; cartes = $cartes; correspondances = $corr; villes = $net.villes
        troncons = $net.troncons; reseauPropre = $true; arcs = @($arc); deck = $deck; futurs = @(); cas = $cas; origines = $origines[$w]; carteDessus = $top }
}


$baseNet = New-World-Net 'VE'   # la carte de l'époque sans monde : celle de VE (chaque monde la remplace)
$fr = [Globalization.CultureInfo]::GetCultureInfo('fr-FR')
$dates = @(); $start = [datetime]'2020-03-09'; for ($i = 0; $i -lt 28; $i++) { $dates += $start.AddDays($i).ToString('dddd d MMMM yyyy', $fr) }
$e20 = [ordered]@{
    id = '2020'; titre = $TX.titre; style = 'Comics'; intro = $TX.intro
    dates = $dates; ouverts = @(2, 3, 4, 9, 10, 11, 16, 17, 18); tirage = [ordered]@{ min = 2; max = 3; total = 22 }
    villes = $baseNet.villes; troncons = $baseNet.troncons; transports = $transports; actions = @($e60.actions | ForEach-Object { Clone-Obj $_ }); decks = @()
    service = (Clone-Obj $e60.service); cas = @(); familles = @()
    terres = $e60.terres; frontieres = $e60.frontieres; etiquettes = $e60.etiquettes; arbres = $e60.arbres
    mondes = $mondes; arcs = @([ordered]@{ cle = 'corridor'; nom = $TX.corridor.nom; etats = $etats }); epilogue = 'N10'; penaliteSuie = 1
    # 30 nov. (Sophie : « toutes les règles de 1840, tout se fait pareil à toutes les époques » ; « un ticket un tronçon » en 2020)
    main = $e40.main; cartesGardees = $e40.cartesGardees; trajetsRestent = $e40.trajetsRestent; mainChoisie = $e40.mainChoisie
    unTronconParTicket = $e40.unTronconParTicket; lundiVendredi = $e40.lundiVendredi; sansPrimes = $e40.sansPrimes
    # 30 nov. : 0 F (et non l'argent de départ de 1840, 10 F depuis le 30 nov.) : la caisse de l'époque d'avant passe en entier
    argentDepart = 0; argentMatin = $e40.argentMatin; objetsLundi = $e40.objetsLundi
    prixRamoneur = $e40.prixRamoneur; comptoirEntier = $e40.comptoirEntier
    objets = @($e40.objets | ForEach-Object { Clone-Obj $_ }); ameliorations = @($e40.ameliorations | ForEach-Object { Clone-Obj $_ })
    speciales = @($e40.speciales | ForEach-Object { Clone-Obj $_ })
    # 30 nov. : le réseau de 2020 repart de zéro (les lignes de 1960 ne passent pas)
    lignesRepartent = $true
    # les 36 visages de 2020, mêmes types et même numérotation qu'en 1960 (repli sur ceux de 1960 tant qu'ils manquent)
    dossierVisages = '2020-illustre/perso'; visages = (Clone-Obj $e60.visages)
}
$ids = @($d.epoques | ForEach-Object { $_.id })
$d.epoques[[array]::IndexOf($ids, '2020')] = $e20
$out = $d | ConvertTo-Json -Depth 30
[IO.File]::WriteAllText($gamePath, $out, $utf8)
($mondes | ForEach-Object { $_.id + ' ' + $_.cas.Count }) -join ' · '
