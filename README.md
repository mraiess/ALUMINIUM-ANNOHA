# ALUMINIUM ANNOHA

Sous Windows 10 ou 11 x64, copiez **dist/Annoha.exe** sur le PC et lancez-le. Le logiciel fonctionne hors connexion. Aucune installation de .NET n’est nécessaire.

## Gestion des articles

Cliquez sur **Ajouter**. Saisissez la référence unique, la désignation, la catégorie et les prix en MAD. Les prix acceptent deux décimales avec une virgule ou un point. Tapez une partie de la référence ou de la désignation pour filtrer la liste. Double-cliquez pour modifier. La suppression d’un article préserve les documents déjà enregistrés.

## Facturation et bons de livraison

1. Cliquez sur **Nouveau** (F2). Choisissez le type et remplacez CLIENT COMPTOIR si besoin.
2. Appuyez sur F3 et tapez quelques lettres. Utilisez les flèches et Entrée ou cliquez sur un résultat. Affinez la recherche si l’article ne figure pas dans les 40 premières suggestions.
3. Cliquez sur la quantité ou le prix unitaire pour le modifier. Tab valide la cellule et Échap annule la saisie en cours. Les quantités acceptent trois décimales. Le total additionne les montants arrondis au centime par ligne.
4. Cliquez sur **Valider** (Ctrl+S). La date et le numéro définitifs sont attribués lors du premier enregistrement. Les factures et bons partagent une séquence avec les préfixes FA et BL.
5. **Imprimer** (Ctrl+P) ouvre le choix de l’imprimante. Utilisez du papier A4. **Exporter PDF** nécessite la fonctionnalité Windows Microsoft Print to PDF.
6. **Historique** (F4) permet de retrouver un document par numéro, date ou client. Ouvrez-le, cliquez sur **Modifier** puis **Valider** pour remplacer la version enregistrée. Le numéro et la date restent identiques.

Les documents affichent uniquement les montants saisis. Faites vérifier les mentions fiscales de vos factures avant usage officiel.

## Sauvegarde et restauration

Les données sont propres au compte Windows utilisé. Le fichier se trouve dans
`%LOCALAPPDATA%\AluminiumAnnoha\annoha.db`.

Après validation des ventes, cliquez sur **Sauvegarder la base** et choisissez un nouveau fichier sur un autre support. Conservez plusieurs copies datées. Les saisies non validées ne sont pas sauvegardées.

Pour restaurer, fermez Annoha puis ouvrez `%LOCALAPPDATA%\AluminiumAnnoha` dans l’Explorateur. Renommez la base existante pour la conserver. Copiez la sauvegarde dans ce dossier sous le nom exact `annoha.db`. Relancez Annoha et contrôlez l’historique.

## Développement

Avec le SDK .NET 10, exécutez `dotnet run --project tests` pour les tests SQLite et `dotnet publish -c Release -o dist` pour générer l’exécutable Windows x64. La restauration initiale des dépendances nécessite Internet.
