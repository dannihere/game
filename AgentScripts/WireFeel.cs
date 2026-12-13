using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WireFeel
{
    public static string All()
    {
        var game = GameObject.Find("Game");
        if (game == null)
            return "missing Game";
        if (game.GetComponent<GameAudio>() == null)
            game.AddComponent<GameAudio>();
        if (game.GetComponent<Feel>() == null)
            game.AddComponent<Feel>();

        EditorSceneManager.MarkSceneDirty(game.scene);
        EditorSceneManager.SaveScene(game.scene);
        return "wired";
    }
}
