using UnityEngine;
using UnityEditor;

namespace AltSystems.AltBackup.Editor
{
    public class AltBackupTerrains : EditorWindow
    {
        static public string version = "1.1";


        [MenuItem("TerrainBackup/Create backup terrain", false, 1)]
        static void Create()
        {

            AltBackupTerrainsCreate w = (AltBackupTerrainsCreate)EditorWindow.GetWindow(typeof(AltBackupTerrainsCreate), true, "Create backup");
            w.minSize = new Vector2(400, 300);
            w.maxSize = new Vector2(400, 300);
            CenterOnMainEditorWindow.CenterOnMainWin(w);
        }

        [MenuItem("TerrainBackup/Restore backup terrain", false, 2)]
        static void Restore()
        {

            AltBackupTerrainsRestore w = (AltBackupTerrainsRestore)EditorWindow.GetWindow(typeof(AltBackupTerrainsRestore), true, "Restore Terrain");
            w.minSize = new Vector2(620, 500);
            w.maxSize = new Vector2(620, 500);
            CenterOnMainEditorWindow.CenterOnMainWin(w);
        }


        [MenuItem("TerrainBackup/About...", false, 3)]
        static void About()
        {

            AboutAltBackup w = (AboutAltBackup)EditorWindow.GetWindow(typeof(AboutAltBackup), true, "About...");
            w.minSize = new Vector2(300, 200);
            w.maxSize = new Vector2(300, 200);
            CenterOnMainEditorWindow.CenterOnMainWin(w);
        }

        

    }
}
