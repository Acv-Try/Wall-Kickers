using UnityEditor;
using UnityEngine;

public static class SaveDataTools
{
    [MenuItem("Tools/Save Data/Reset Highest Score")]
    private static void ResetHighScore()
    {
        if (!EditorUtility.DisplayDialog("Reset Highest Score",
                "Delete the saved highest score? This cannot be undone.", "Reset", "Cancel"))
            return;

        PlayerPrefsHighScoreStore.Reset();
        Debug.Log("Highest score save data deleted.");
    }

    [MenuItem("Tools/Save Data/Delete All Save Data")]
    private static void DeleteAll()
    {
        if (!EditorUtility.DisplayDialog("Delete All Save Data",
                "Delete ALL PlayerPrefs for this project? This cannot be undone.", "Delete", "Cancel"))
            return;

        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        Debug.Log("All PlayerPrefs deleted.");
    }
}
