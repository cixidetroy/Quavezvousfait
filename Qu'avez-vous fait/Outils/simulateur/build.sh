#!/bin/sh
# Simulateur d'équilibrage de 1840 : les vraies règles (Assets/BureauCarbone/Scripts/Core) jouées par un robot, hors d'Unity.
# Compiler : sh Outils/simulateur/build.sh   (depuis le dossier du projet Unity ; Visual Studio 2022 requis pour csc)
# Lancer :   Outils/simulateur/sim.exe Assets/BureauCarbone/Resources/bureau-carbone-v0.json base
#            (jeux : base, main, main2, ressenti, ressenti2, ressenti3, ressenti4, messager, prop, prop3, prop5, prop6, prop6s, prop6l, succ:<ville>, near:<ville>, p5near:<ville>)
#            29 nov., le grand test : gt-etat, gt-verif, gt-ref, gt-delais, gt-essais, gt-rythme, gt-argent, gt-carte, gt-tickets, gt-lignes,
#            gt-cascade, gt-reglages (GrandTest.cs, GrandTestJeux.cs ; résultats dans Outils/simulateur/resultats/)
cd "$(dirname "$0")"
T=$(pwd -W 2>/dev/null || pwd)
CSC=$(ls "/c/Program Files/Microsoft Visual Studio/2022/"*/MSBuild/Current/Bin/Roslyn/csc.exe | head -1)
cd ../../Assets/BureauCarbone/Scripts/Core
"$CSC" -nologo -langversion:latest -nowarn:CS0162,CS0168,CS0219,CS0414,CS0649,CS0169 -out:"$T/sim.exe" -r:System.Web.Extensions.dll *.cs \
  "$T/Shim.cs" "$T/Sim.cs" "$T/Robot.cs" "$T/Joueur.cs" "$T/Experiments.cs" "$T/Ressenti.cs" "$T/GrandTest.cs" "$T/GrandTestJeux.cs"
