param([string]$Root)
# Fabrique l'époque 1960 de bureau-carbone-v0.json à partir de Docs/bureau-carbone-1960-donnees.json (chiffres),
# du texte du GDD 1960 v4 (Docs/Le_Bureau_Carbone_GDD_1960_dossiers_v4.docx) et de gen1960-textes.json (variantes écrites pour le jeu, futurs, intros).
# Usage : powershell -File Outils\1960\gen1960.ps1 -Root <dossier du projet Unity>
# Met aussi le calendrier de 1840 au rythme du 26 nov. (pas d'apostrophe typographique dans ce fichier : PowerShell 5.1 la lit comme un guillemet)
$ErrorActionPreference = 'Stop'
$utf8 = New-Object System.Text.UTF8Encoding($false)
$apos = [string][char]0x2019
$gamePath = Join-Path $Root 'Assets\BureauCarbone\Resources\bureau-carbone-v0.json'
$d = [IO.File]::ReadAllText($gamePath, [Text.Encoding]::UTF8) | ConvertFrom-Json
$src = [IO.File]::ReadAllText((Join-Path $Root 'Docs\bureau-carbone-1960-donnees.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
$TX = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'gen1960-textes.json'), [Text.Encoding]::UTF8) | ConvertFrom-Json
# le texte du GDD, lu dans le .docx (paragraphes en lignes, cellules séparées par « | »)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [IO.Compression.ZipFile]::OpenRead((Join-Path $Root 'Docs\Le_Bureau_Carbone_GDD_1960_dossiers_v4.docx'))
$rd = New-Object IO.StreamReader(($zip.Entries | Where-Object { $_.FullName -eq 'word/document.xml' }).Open())
$xml = $rd.ReadToEnd(); $rd.Close(); $zip.Dispose()
$gdd = [Net.WebUtility]::HtmlDecode(($xml -replace '</w:p>', "`n" -replace '</w:tc>', ' | ' -replace '<w:tab/>', "`t" -replace '<[^>]+>', '')) -split "`n"

$cityKey = @{ 'Bruxelles'='bru'; 'Anvers'='anv'; 'Gand'='gan'; 'Ostende'='ost'; 'Liège'='lie'; 'Namur'='nam'; 'Lille'='lil'; 'Paris'='par'; 'Londres'='lon' }
$foreign = @('lil','par','lon')
$terrain = @{ 'route'='road'; 'rail'='rail'; 'mer'='sea'; 'air'='air'; 'tram'='tram' }
$suffix = @{ 'road'='r'; 'rail'='t'; 'sea'='s'; 'air'='a'; 'tram'='m' }
$carKey = @{ 'Autocar'='autocar'; 'Voiture'='voiture'; 'Vélo'='velo'; 'Car-ferry'='carferry'; 'Train électrique'='trainelec'; 'Train de nuit'='trainnuit'; 'Avion à réaction'='avion'; 'Tram vicinal'='tram' }
$key1840 = @{ 'Diligence'='diligence'; 'Cavalier'='cavalier'; 'Messager'='messager'; 'Malle-poste'='malle'; 'Voilier'='voilier'; 'Bateau à vapeur'='vapeur'; 'Train à vapeur'='train' }

# ---------------------------------------------------------------- les fiches du GDD
$fiches = @{}
$cur = $null
foreach ($line in $gdd) {
    if ($line -match ('^(\d\d|[ABC]\d)  (.+?) ' + [char]0x2014 + ' ')) { $cur = @{ nom = $Matches[2] }; $fiches[$Matches[1]] = $cur; continue }
    if ($cur -eq $null) { continue }
    if ($line.Trim() -eq '') { $cur = $null; continue }
    if ($line -match '^«\s*(.+?)\s*»\s*$') { $cur.replique = $Matches[1]; continue }
    foreach ($p in @(@('À TEMPS','ok'), @('EN RETARD','retard'), @('MAUVAISE VILLE','mv'), @('REFUS','refus'), @('BANC','banc'), @('VARIANTE DE MONDE','monde'))) {
        if ($line.StartsWith($p[0] + '  ')) { $cur[$p[1]] = $line.Substring($p[0].Length + 2).Trim() }
    }
}
function Get-Contexte($f, $w) {
    if (-not $f.monde) { return '' }
    foreach ($part in ($f.monde -split '\s·\s(?=[ABC] : )')) { if ($part -match "^$w : (.+)$") { return $Matches[1].Trim() } }
    return ''
}
function Get-Over($k, $field) { $o = $TX.variantes.$k; if ($o -ne $null -and $o.$field) { return $o.$field } return $null }
$visage = @{ '01'='f';'02'='f';'03'='f';'04'='m';'05'='f';'06'='m';'07'='f';'08'='m';'10'='m';'11'='f';'12'='f';'14'='f';'15'='garcon';'16'='f';'17'='f';'18'='m';'19'='1';'20'='f';'21'='m';'22'='f';'23'='f';'24'='m';'25'='m';'27'='f';'28'='m';'29'='f';'A1'='f';'A2'='m';'A3'='m';'B1'='f';'B2'='m';'B3'='f';'C1'='f';'C2'='m';'C3'='f' }

# ---------------------------------------------------------------- le calendrier
$fr = [Globalization.CultureInfo]::GetCultureInfo('fr-FR')
function Get-Dates($start) { $l = @(); for ($i = 0; $i -lt 28; $i++) { $l += $start.AddDays($i).ToString('dddd d MMMM yyyy', $fr) }; return ,$l }
$open = @(2, 3, 4, 9, 10, 11, 16, 17, 18)

$e40 = $d.epoques | Where-Object { $_.id -eq '1840' }
$e40.ouverts = $open
$e40.intro = $TX.intro1840
foreach ($v in $e40.villes) { $v | Add-Member -NotePropertyName etranger -NotePropertyValue ($foreign -contains $v.cle) -Force }
$d.version = $TX.version

# ---------------------------------------------------------------- 1960
function Clone-Obj($o) { return ($o | ConvertTo-Json -Depth 30 | ConvertFrom-Json) }
$base = @()
foreach ($t in $e40.troncons) { $c = Clone-Obj $t; $c.amelioration = 0; $c | Add-Member -NotePropertyName lundi -NotePropertyValue 0 -Force; $base += $c }
function New-Edge($a, $b, $ter, $len, $lundi) {
    $type = $terrain[$ter]; $ka = $cityKey[$a]; $kb = $cityKey[$b]
    $pair = @($base | Where-Object { ($_.a -eq $ka -and $_.b -eq $kb) -or ($_.a -eq $kb -and $_.b -eq $ka) })
    $dec = 0
    if (($pair | Where-Object type -eq 'road') -and ($pair | Where-Object type -eq 'rail')) { $dec = 0 } elseif ($pair.Count -gt 0) { $dec = 8 }
    return [ordered]@{ cle = "$ka-$kb-" + $suffix[$type]; a = $ka; b = $kb; type = $type; longueur = [int]$len; decalage = $dec; points = @(); amelioration = 0; lundi = [int]$lundi }
}
$mods = @{ autocar=@('vitesse','fumee'); voiture=@('places','fumee'); velo=@('vitesse','places'); carferry=@('fumee','vitesse'); trainelec=@('places','cout'); trainnuit=@('vitesse','cout'); avion=@('fumee','cout'); tram=@('vitesse','places') }
$rare = @('carferry','trainelec','trainnuit','avion')
# le nom du dessin du ticket (Resources/Melissa/tickets 1960/, sinon Resources/Provisoire/tickets 1960/)
$image = @{ autocar='autocar'; voiture='voiture'; velo='velo'; carferry='car_ferry'; trainelec='train_electrique'; trainnuit='train_de_nuit'; avion='avion'; tram='tram_vicinal' }
# le monde de 2020 où mène chaque futur (dans l'ordre des colonnes du passage du deck, Docs/2020/transports-2020.json)
$vers2020 = @{ A = @('VI','VE','PJ','ES'); B = @('MM','EM','ES','MV'); C = @('AH','ST','PJ','MV') }
$transports = @()
foreach ($p in $src.transports.PSObject.Properties) {
    $k = $carKey[$p.Name]; $t = $p.Value
    $r = 'commune'; if ($rare -contains $k) { $r = 'rare' }
    $transports += [ordered]@{ cle = $k; nom = $p.Name; type = $terrain[$t.terrain]; vitesse = [int]$t.vitesse; places = [int]$t.places; cout = [int]$t.cout; fumee = [int]$t.fumee; comptoir = 0
        rarete = $r; ameliorationA = $mods[$k][0]; ameliorationB = $mods[$k][1]; image = $image[$k] }
}

$mondes = @()
foreach ($w in @('A', 'B', 'C')) {
    $m = $src.mondes.$w
    $tw = $TX.mondes.$w
    $tr = @()
    foreach ($t in $m.troncons_base) { if ($t.terrain -eq 'tram') { $tr += New-Edge $t.a $t.b $t.terrain $t.longueur 0 } }
    foreach ($l in $m.lignes_du_lundi) { foreach ($t in $l.troncons) { $tr += New-Edge $t.a $t.b $t.terrain $t.longueur $l.semaine } }
    $corr = @(); $vers = @{}
    foreach ($p in $m.correspondance_1840.PSObject.Properties) { $corr += [ordered]@{ de = $key1840[$p.Name]; vers = $carKey[$p.Value] }; $vers[$key1840[$p.Name]] = $carKey[$p.Value] }
    $deck = [ordered]@{ nom = 'Le bureau'; description = ('Le deck de 1840 « Le bureau », passé en 1960 (' + $m.nom + ').'); provisoire = $false
        cartes = @($vers['cavalier'], $vers['cavalier'], $vers['messager'], $vers['messager'], $vers['voilier'], $vers['voilier'], '?rare', '?telegraphe|portevoix|express') }
    $cas = @()
    foreach ($x in $m.dossiers) {
        $id = [string]$x.id
        $f = $fiches[$id]; if ($f -eq $null) { throw "fiche $id introuvable" }
        $ok = $w + $id
        $cid = $id; if ($id -match '^\d') { $cid = 'M' + $id }
        $city = $cityKey[$x.ville]
        $nom = Get-Over $ok 'nom'; if (-not $nom) { $nom = $f.nom }
        $rep = Get-Over $ok 'replique'; if (-not $rep) { $rep = $f.replique }
        $mv = Get-Over $ok 'mv'; if (-not $mv) { $mv = $f.mv }
        $banc = Get-Over $ok 'banc'; if (-not $banc) { $banc = $f.banc }
        $sig = ''; if ($x.signature_2020 -ne 'neutre') { $sig = ([string]$x.signature_2020).Replace("'", $apos) }
        $smin = 0; if ([int]$x.semaine_min -gt 1) { $smin = [int]$x.semaine_min }
        foreach ($need in @('replique', 'ok', 'retard', 'mv', 'refus', 'banc')) { if (-not $f[$need]) { throw "fiche $id : $need manquant" } }
        $cas += [ordered]@{
            cle = $cid; id = $cid; qui = $nom; metier = ''; fil = ''; variante = ''; requiert = ''
            ville = $city; arc = ''; jour = 1; apres = ''; semaine = 0; avecUrgence = $false
            semaineMin = $smin; premierJour = [bool]$x.jour_1; signature = $sig; contexte = (Get-Contexte $f $w)
            places = [int]$x.places; fenetre = [int]$x.fenetre; delai = 0; prime = [int]$x.bonus; billet = [int]$x.billet; etranger = ($foreign -contains $city)
            replique = $rep; texteOk = $f.ok; texteKo = $f.retard; texteRetard = $f.retard
            texteMauvaiseVille = $mv; texteRefus = $f.refus; texteBanc = $banc
            echo1960 = ''; provisoire = ''; visage = $visage[$id]
        }
    }
    $futurs = @(); $fi = 0
    foreach ($f in $tw.futurs) { $c = Clone-Obj $f; $c | Add-Member -NotePropertyName vers -NotePropertyValue $vers2020[$w][$fi] -Force; $futurs += $c; $fi++ }
    $mondes += [ordered]@{ cle = $tw.cle; id = $w; nom = $m.nom; intro = $tw.intro; cartes = @($m.cartes | ForEach-Object { $carKey[$_] }); correspondances = $corr
        troncons = $tr; deck = $deck; futurs = $futurs; cas = $cas }
}
$villes = @(); foreach ($v in $e40.villes) { $villes += (Clone-Obj $v) }
$e60 = [ordered]@{
    id = '1960'; titre = 'Agence Vandermeulen · Bruxelles, 120 ans plus tard'; style = 'Ligne claire couleur'; intro = $TX.intro1960
    dates = (Get-Dates ([datetime]'1960-03-07')); ouverts = $open; tirage = [ordered]@{ min = 2; max = 3 }
    villes = $villes; troncons = $base; transports = $transports; actions = @($e40.actions | ForEach-Object { Clone-Obj $_ }); decks = @()
    service = (Clone-Obj $e40.service); cas = @(); familles = @()
    terres = $e40.terres; frontieres = $e40.frontieres; etiquettes = $e40.etiquettes; arbres = $e40.arbres
    mondes = $mondes; arcs = @($TX.arcs)
}
$ids = @($d.epoques | ForEach-Object { $_.id })
$d.epoques[[array]::IndexOf($ids, '1960')] = $e60
$out = $d | ConvertTo-Json -Depth 30
[IO.File]::WriteAllText($gamePath, $out, $utf8)
($mondes | ForEach-Object { $_.nom + ' : ' + $_.cas.Count + ' dossiers, ' + $_.troncons.Count + ' tronçons en plus' }) -join ' · '
