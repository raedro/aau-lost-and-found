This folder is required by LocalDB.

The connection string in Web.config uses:
    AttachDbFilename=|DataDirectory|\LostAndFound.mdf

|DataDirectory| resolves to this App_Data\ folder at runtime.

To create the database:
1. Open SQL Server Object Explorer in Visual Studio
2. Connect to (localdb)\MSSQLLocalDB
3. Open a New Query window
4. Run: SQLScripts\CreateFullDatabase.sql
   (This creates the LostAndFound database, all tables, FKs,
    CHECK constraints, indexes, and seeds all required data.)

The .mdf and .ldf files will appear in this folder automatically
once the application runs and LocalDB attaches the database.
