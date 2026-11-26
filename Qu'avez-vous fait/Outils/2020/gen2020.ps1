param([string]$Root)
# Fabrique l'époque 2020 de bureau-carbone-v0.json à partir de :
#  - Docs/2020/Le_Bureau_Carbone_2020_v4_1.md (fait foi : les 36 dossiers, le corridor) ;
#  - Docs/2020/transports-2020.json (les 21 transports, les terrains, le passage du deck 1960 -> 2020) ;
#  - gen2020-textes.json (textes écrits pour le jeu : intros, échos, variantes de jeu, noms du corridor) ;
#  - l'époque 1960 déjà dans le JSON du jeu (carte de base, actions, decks de 1960).
# Usage : powershell -File Outils\2020\gen2020.ps1 -Root <dossier du projet Unity>   (lancer gen1960.ps1 avant, s'il a changé)
# Pas d'apostrophe typographique dans ce fichier : PowerShell 5.1 la lit comme un guillemet.
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$gamePath = Join-Path $Root 'Assets\BureauCarbone\Resources\bureau-carbone-v0.json'
$d = [IO.File]::ReadAllText($gamePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$src = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\transports-2020.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$TX = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'gen2020-textes.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$md = [IO.File]::ReadAllText((Join-Path $Root 'Docs\2020\Le_Bureau_Carbone_2020_v4_1.md'), [Text.Encoding]::UTF8) -split "`r?`n"
function Clone-Obj($o) { return ($o | ConvertTo-Json -Depth 30 | ConvertFrom-Json) }

# ================================================================ PROVISOIRE : valeurs de test, en attendant Sophie
# Les chiffres des 21 cartes ne sont pas fixés (null dans transports-2020.json). Valeurs de test pour pouvoir jouer, sans équilibrage.
# vitesse, places, cout, fumee, rarete, amelioration A, amelioration B
# Rareté : les 3 cartes communes aux 9 mondes sont communes, les 2 cartes propres à chaque monde sont rares.
$PROVISOIRE_cartes = @{
    velo                   = @(1, 1, 1, 0, 'commune', 'vitesse', 'places')
    autocar                = @(2, 6, 2, 1, 'commune', 'vitesse', 'fumee')
    train                  = @(3, 4, 3, 0, 'commune', 'places', 'cout')
    capsule_express        = @(5, 2, 5, 1, 'rare', 'places', 'cout')
    trottinette            = @(2, 1, 1, 0, 'rare', 'vitesse', 'places')
    draisine               = @(1, 2, 1, 0, 'rare', 'vitesse', 'places')
    vieille_voiture        = @(2, 3, 2, 2, 'rare', 'fumee', 'places')
    train_hydrogene        = @(3, 4, 3, 0, 'rare', 'vitesse', 'cout')
    voilier_cargo          = @(2, 4, 2, 0, 'rare', 'vitesse', 'places')
    navette_lunaire        = @(4, 2, 4, 2, 'rare', 'fumee', 'cout')
    monorail               = @(4, 3, 3, 0, 'rare', 'places', 'cout')
    jet_prive              = @(6, 1, 6, 4, 'rare', 'fumee', 'cout')
    avion_low_cost         = @(5, 6, 1, 3, 'rare', 'fumee', 'places')
    train_de_nuit_europeen = @(2, 6, 3, 0, 'rare', 'vitesse', 'cout')
    tram_transfrontalier   = @(2, 4, 1, 0, 'rare', 'vitesse', 'places')
    bateau_a_vapeur        = @(2, 6, 2, 2, 'rare', 'fumee', 'vitesse')
    train_a_vapeur         = @(2, 6, 2, 2, 'rare', 'fumee', 'vitesse')
    velo_cargo             = @(1, 2, 1, 0, 'rare', 'vitesse', 'places')
    carriole               = @(1, 3, 1, 0, 'rare', 'vitesse', 'places')
    metro                  = @(3, 6, 2, 0, 'rare', 'places', 'cout')
    ascenseur              = @(2, 4, 1, 0, 'rare', 'vitesse', 'places')
}
# Billet de test (les billets de 2020 ne sont pas fixés, sauf N10 et N21 : 0 F) : 2 F par place.
$PROVISOIRE_billetParPlace = 2
# Carte de test (la carte de 2020 n'est pas faite) : la carte de 1960 avec ses lignes du lundi de rail, plus, monde par monde,
# la colonie lunaire (ES), la sortie extérieure et des galeries (ST), le tram transfrontalier (EM), Londres par le rail (ES, EM).
$PROVISOIRE_villes = @{
    ES = @([ordered]@{ cle = 'lun'; nom = 'Colonie lunaire'; x = 800; y = 40; etiquetteAGauche = $true; decalageEtiquette = 0; etranger = $false })
    ST = @([ordered]@{ cle = 'sor'; nom = 'Sortie extérieure'; x = 600; y = 225; etiquetteAGauche = $false; decalageEtiquette = 0; etranger = $false })
}
# a, b, terrain, longueur, lundi
$PROVISOIRE_troncons = @{
    ES = @(@('bru', 'lun', 'space', 4, 1), @('lil', 'lon', 'rail', 3, 0))
    EM = @(@('bru', 'lil', 'tram', 3, 0), @('gan', 'lil', 'tram', 2, 0), @('lil', 'lon', 'rail', 3, 0))
    MM = @(@('bru', 'lon', 'air', 5, 0), @('bru', 'par', 'air', 5, 0))
    ST = @(@('bru', 'sor', 'gallery', 1, 0), @('bru', 'anv', 'gallery', 2, 0), @('bru', 'lie', 'gallery', 3, 0))
}
# ================================================================ fin des valeurs PROVISOIRES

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
    if ($u.Contains('SORTIE')) { return 'sor' }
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
    $k = $p.Name; $t = $p.Value; $v = $PROVISOIRE_cartes[$k]
    if ($v -eq $null) { throw "pas de valeurs de test pour $k" }
    $transports += [ordered]@{ cle = $k; nom = $t.nom; type = $terrain[$t.terrain]; vitesse = $v[0]; places = $v[1]; cout = $v[2]; fumee = $v[3]; comptoir = 0
        rarete = $v[4]; ameliorationA = $v[5]; ameliorationB = $v[6]; image = $k }
}

# ---------------------------------------------------------------- la carte de base : celle de 1960, avec ses lignes de rail du lundi
$e60 = $d.epoques | Where-Object { $_.id -eq '1960' }
$base = @(); foreach ($t in $e60.troncons) { $base += (Clone-Obj $t) }
$seen = @{}; foreach ($t in $base) { $seen[$t.cle] = $true }
foreach ($m in $e60.mondes) { foreach ($t in $m.troncons) { if ($t.lundi -gt 0 -and $t.type -eq 'rail' -and -not $seen[$t.cle]) { $c = Clone-Obj $t; $c.lundi = 0; $base += $c; $seen[$t.cle] = $true } } }
$villes = @(); foreach ($v in $e60.villes) { $villes += (Clone-Obj $v) }
function New-Edge($a, $b, $type, $len, $lundi) {
    $pair = @($base | Where-Object { ($_.a -eq $a -and $_.b -eq $b) -or ($_.a -eq $b -and $_.b -eq $a) })
    $dec = 0; if ($pair.Count -gt 0) { $dec = 12 }
    return [ordered]@{ cle = "$a-$b-" + $suffix[$type]; a = $a; b = $b; type = $type; longueur = [int]$len; decalage = $dec; points = @(); amelioration = 0; lundi = [int]$lundi; provisoire = $true }
}

# ---------------------------------------------------------------- un dossier pour un monde
function New-Cas($id, $w) {
    $f = $fiches[$id]; if ($f -eq $null) { throw "fiche $id introuvable" }
    foreach ($need in @('replique', 'ok', 'retard', 'mv', 'refus', 'banc')) { if (-not $f[$need]) { throw "fiche $id : $need manquant" } }
    $h = Get-Head $f
    $rep = $f.replique; $mv = $f.mv; $ville = $h.ville; $places = $h.places; $fen = $h.fenetre; $first = $false
    $var = $TX.variantes.$id
    if ($var -ne $null -and $var.$w -ne $null) {
        $o = $var.$w
        if ($o.ville) { $ville = $o.ville }
        if ($o.places) { $places = [int]$o.places }
        if ($o.fenetre) { $fen = [int]$o.fenetre }
        if ($o.premierJour) { $first = $true }
        foreach ($r in @($o.remplacer)) { if ($r -eq $null) { continue }; if ($r[0] -eq 'replique') { $rep = $rep.Replace($r[1], $r[2]) } else { $mv = $mv.Replace($r[1], $r[2]) } }
    }
    $billet = $places * $PROVISOIRE_billetParPlace; if ($h.billet -ge 0) { $billet = $h.billet }
    $q = [string][char]0x2019
    $rep = $rep.Replace("'", $q); $mv = $mv.Replace("'", $q)
    $ctx = ''; if ($id -eq 'N10' -and $TX.lina.$w) { $ctx = $TX.lina.$w }
    $par = @()
    foreach ($o in @('A', 'B', 'C')) {
        $t = $f['mem' + $o]; $x = $TX.origines.$id; if ($x -ne $null -and $x.$o) { $t = $x.$o }
        if ($t) { $par += [ordered]@{ origine = $o; texte = $t.Replace("'", $q) } }
    }
    $echos = @(); foreach ($e in @($TX.echos.$id)) { if ($e -ne $null) { $echos += [ordered]@{ si = $e.si; issue = $e.issue; texte = $e.texte; origine = [string]$e.origine } } }
    return [ordered]@{
        cle = $id; id = $id; qui = $f.qui.Replace("'", $q); metier = ''; fil = ''; variante = ''; requiert = ''
        ville = $ville; arc = ''; jour = 1; apres = ''; semaine = 0; avecUrgence = $false
        semaineMin = 0; premierJour = $first; signature = ''; contexte = $ctx
        jourImpose = 0; obligatoire = $false; origine = ''; parOrigine = $par; echos = $echos
        places = $places; fenetre = $fen; delai = 0; prime = $h.bonus; billet = $billet; etranger = ($foreign -contains $ville)
        replique = $rep; texteOk = $f.ok.Replace("'", $q); texteKo = $f.retard.Replace("'", $q); texteRetard = $f.retard.Replace("'", $q)
        texteMauvaiseVille = $mv; texteRefus = $f.refus.Replace("'", $q); texteBanc = $f.banc.Replace("'", $q)
        echo1960 = ''; provisoire = ''; visage = $visage[$id]
    }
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
    $tr = @(); foreach ($t in @($PROVISOIRE_troncons[$w])) { if ($t -ne $null) { $tr += New-Edge $t[0] $t[1] $t[2] $t[3] $t[4] } }
    $vl = @(); foreach ($v in @($PROVISOIRE_villes[$w])) { if ($v -ne $null) { $vl += $v } }
    $cas = @()
    for ($i = 1; $i -le 21; $i++) {
        $c = New-Cas ('N{0:D2}' -f $i) $w
        if ($c.id -eq 'N16' -or $c.id -eq 'N17') { $c.semaine = 2 }
        if ($c.id -eq 'N18') { $c.semaine = 3 }
        if ($c.id -eq 'N10') { $c.jourImpose = 9 }
        $cas += $c
    }
    $c = New-Cas $exclusif[$w] $w; $c.premierJour = $true; $cas += $c
    if ($partage[$w]) { $c = New-Cas $partage[$w] $w; $c.obligatoire = $true; $cas += $c }
    foreach ($o in ($origines[$w] -split '\|')) { $c = New-Cas $origineDossier[$o] $w; $c.obligatoire = $true; $c.origine = $o; $cas += $c }
    $top = ''; if ($w -eq 'ES') { $top = 'navette_lunaire' }
    $mondes += [ordered]@{ cle = $w; id = $w; nom = $tw.nom; intro = $tw.intro; cartes = $cartes; correspondances = $corr; villes = $vl
        troncons = $tr; deck = $deck; futurs = @(); cas = $cas; origines = $origines[$w]; carteDessus = $top }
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

$fr = [Globalization.CultureInfo]::GetCultureInfo('fr-FR')
$dates = @(); $start = [datetime]'2020-03-09'; for ($i = 0; $i -lt 28; $i++) { $dates += $start.AddDays($i).ToString('dddd d MMMM yyyy', $fr) }
$e20 = [ordered]@{
    id = '2020'; titre = $TX.titre; style = 'Comics'; intro = $TX.intro
    dates = $dates; ouverts = @(2, 3, 4, 9, 10, 11, 16, 17, 18); tirage = [ordered]@{ min = 2; max = 3; total = 22 }
    villes = $villes; troncons = $base; transports = $transports; actions = @($e60.actions | ForEach-Object { Clone-Obj $_ }); decks = @()
    service = (Clone-Obj $e60.service); cas = @(); familles = @()
    terres = $e60.terres; frontieres = $e60.frontieres; etiquettes = $e60.etiquettes; arbres = $e60.arbres
    mondes = $mondes; arcs = @([ordered]@{ cle = 'corridor'; nom = $TX.corridor.nom; etats = $etats }); epilogue = 'N10'; penaliteSuie = 1
}
$ids = @($d.epoques | ForEach-Object { $_.id })
$d.epoques[[array]::IndexOf($ids, '2020')] = $e20
$out = $d | ConvertTo-Json -Depth 30
[IO.File]::WriteAllText($gamePath, $out, $utf8)
($mondes | ForEach-Object { $_.id + ' ' + $_.cas.Count }) -join ' · '
