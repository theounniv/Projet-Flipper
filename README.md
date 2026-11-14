# Campus des Vosges - Projet Unity

## Ouvrir et jouer

1. Dans Unity Hub, ajouter ce dossier `ProjetUnity` avec **Unity 6000.6.0f1** (Unity 6.6).
2. Laisser Unity restaurer les packages et importer les ressources.
3. Ouvrir `Assets/CampusVosges/Scenes/CampusVosges.unity`.
4. Choisir le format **16:9 / 1920 × 1080** dans la vue Game, puis appuyer sur Play. L'exécutable Windows démarre en plein écran sans bordure ; le jeu et les scores à droite forment un seul rectangle, dans le cadre délimité sur la photo de référence. Le décor qui dépasse est coupé aux bords du socle, et la bande vide après les batteurs est supprimée. Le panneau des scores reste aligné sur toute la hauteur du jeu. Le cadrage s'adapte aussi aux autres proportions sans étirer le plateau ni les textes.
5. Appuyer sur **Espace / Start** pour commencer et lancer la bille.

Le projet utilise le pipeline **Built-in**. Les batteurs sont à gauche de l'écran et le panneau des scores à droite. **Le joueur se place du côté des batteurs**, au bord gauche de l'écran natif : les scores, les commandes et les messages sont orientés pour être lus depuis cette position. Sur un moniteur de bureau en paysage, cette interface apparaît donc tournée de 90° ; sur la borne, elle est dans le sens de lecture du joueur.

## Commandes

| Action | Clavier | Console Xinmotek |
| --- | --- | --- |
| Batteur gauche | A ou flèche gauche | `trigger` |
| Batteur droit | D ou flèche droite | `button5` |
| Commencer, lancer ou rejouer | Espace ou Entrée | `button4` |
| Quitter / arrêter Play | Échap ou Suppr | `button2` |

Le mapping fourni en cours est intégré dans `Assets/CampusVosges/PinballControls.inputactions`. Modifier les bindings dans cet asset si le matériel utilise un autre câblage ; `PinballControls.cs` est généré automatiquement. La console réelle reste à tester : les commandes ont été vérifiées avec un périphérique Xinmotek simulé.

## Règles

Trois billes par partie. Un bumper rapporte 100 points et une cible latérale 50 points. Après une sortie, appuyer sur Start pour lancer la bille suivante. Le classement des cinq meilleurs scores est sauvegardé après une partie terminée.

Les quatre décors se succèdent à 0, 500, 1 000 et 1 500 points : IUT, sommets vosgiens, industries et Tour de la Liberté stylisée.

La pente ramène la bille vers les batteurs avec une accélération de 5,8 m/s². Une pente latérale progressive dirige les billes des côtés vers l'entrée des batteurs, comme un entonnoir. Elle s'atténue à leur approche et ne s'applique pas au couloir de lancement.

## Organisation

- `Assets/CampusVosges/Scenes` : scène jouable unique.
- `Assets/CampusVosges/Scripts` : partie, physique, commandes et interface.
- `Assets/CampusVosges/Models`, `Generated`, `Branding` : ressources utilisées et attribution des logos.
- `Assets/CampusVosges/Editor` : outils de construction et vérification de la scène.
- `Packages` et `ProjectSettings` : dépendances et configuration Unity.

Le menu **Campus Vosges > Vérifier la scène livrée** contrôle sa structure. Le menu de reconstruction régénère la scène de référence : sauvegarder ailleurs ses modifications manuelles avant de l'utiliser.

Pour vérifier la scène enregistrée et compiler sans la reconstruire, utiliser Unity en ligne de commande avec `-batchmode -quit -executeMethod ComplianceBuild.VerifyAndBuild`. Lancer ensuite l'exécutable avec `--verify -screen-fullscreen 0 -screen-width 1920 -screen-height 1080` pour les tests de physique, commandes, scores, niveaux et cadrage. Le mode `--verify --reload-check` contrôle la persistance du classement et le cadrage à la résolution choisie. Les rapports JSON et captures sont écrits dans `output/verification`, près du dossier de compilation. Les scores des tests utilisent une sauvegarde distincte de celle des joueurs.

Pour compiler un exécutable, utiliser **File > Build Profiles**, choisir Windows et conserver la scène `CampusVosges.unity` dans la liste des scènes.

Équipe : GUESMI Delya, DURNEY Julien, BOREL Théo, KABA Abdoulaye.
