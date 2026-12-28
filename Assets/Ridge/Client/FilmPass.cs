using UnityEngine;
namespace Ridge.UnityClient
{
    public sealed class FilmPass : MonoBehaviour
    {
        public Game game;
        Material grade;
        void OnRenderImage(RenderTexture input, RenderTexture output)
        {
            if (game == null || game.settings.low)
            {
                Graphics.Blit(input, output);
                return;
            }
            if (!grade)
            {
                var shader = Resources.Load<Shader>("Film");
                if (!shader || !shader.isSupported)
                {
                    Graphics.Blit(input, output);
                    return;
                }
                grade = new Material(shader);
            }
            grade.SetVector("film", new Vector4(game.view.light, game.Live ? Mathf.Clamp01(game.Self.hit * 2) : 0, 0, 0));
            Graphics.Blit(input, output, grade);
        }
        void OnDestroy()
        {
            if (grade)
                Destroy(grade);
        }
    }
}
