using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>No editor, o Play sempre começa pela cena do Menu, não importa qual cena está aberta.</summary>
[InitializeOnLoad]
public static class PlayFromMenu
{
    static PlayFromMenu()
    {
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Menu.unity");
    }
}
