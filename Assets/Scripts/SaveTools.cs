using System.IO;
using UnityEditor;
using UnityEngine;

public static class SaveTools
{
    [MenuItem("Tools/Save/Open Save Folder")]
    static void OpenFolder()
    {
        string file = Path.Combine(Application.persistentDataPath, "save.json");
        EditorUtility.RevealInFinder(File.Exists(file) ? file : Application.persistentDataPath);
    }

    [MenuItem("Tools/Save/Delete Save File")]
    static void DeleteSave()
    {
        SaveSystem.Delete();
        Debug.Log("Save deleted: " + Application.persistentDataPath);
    }
}