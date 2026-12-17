using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Raketka;

public sealed partial class Game1
{
    private const float RoundTitleHoldSeconds = 0.6f;
    private const float RoundTitleGrowSeconds = 0.55f;
    private const float RoundTitleBurstSeconds = 1.15f;
    private const float RoundTitleDuration = RoundTitleHoldSeconds + RoundTitleGrowSeconds + RoundTitleBurstSeconds;
    private const float RoundTitleBurstScale = 1.65f;

    private readonly RoundTitleArt[] roundTitles = new RoundTitleArt[2];
    private RoundTitle roundTitle;
    private float roundTitleElapsed;

    private enum RoundTitle { None, Start, GameOver }
    private readonly record struct RoundTitleArt(string Text, Vector2 Size, TitleDot[] Dots);
    private readonly record struct TitleDot(Vector2 Origin, Vector2 Destination);

    private void BeginRoundTitle(RoundTitle title)
    {
        roundTitle = title;
        roundTitleElapsed = 0f;
    }

    private void UpdateRoundTitle(float elapsed)
    {
        if (roundTitle == RoundTitle.None)
            return;

        roundTitleElapsed += elapsed;
        if (roundTitleElapsed >= RoundTitleDuration)
            roundTitle = RoundTitle.None;
    }

    private void LoadRoundTitles()
    {
        for (int i = 0; i < roundTitles.Length; i++)
        {
            string label = i == 0 ? "START" : "GAME OVER";
            Vector2 size = scoreFont.MeasureString(label);
            var inset = new Vector2(4f);
            int width = (int)MathF.Ceiling(size.X + inset.X * 2f);
            int height = (int)MathF.Ceiling(size.Y + inset.Y * 2f);
            using var mask = new RenderTarget2D(GraphicsDevice, width, height, false, SurfaceFormat.Color,
                DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
            GraphicsDevice.SetRenderTarget(mask);
            try
            {
                GraphicsDevice.Clear(Color.Transparent);
                spriteBatch.Begin(samplerState: SamplerState.PointClamp);
                spriteBatch.DrawString(scoreFont, label, inset, Color.White);
                spriteBatch.End();
            }
            finally
            {
                GraphicsDevice.SetRenderTarget(null);
            }

            var pixels = new Color[width * height];
            mask.GetData(pixels);
            var dots = new List<TitleDot>();
            var random = new Random(128 + i);
            var center = inset + size / 2f;
            for (int y = 0; y < height; y += 3)
            {
                for (int x = 0; x < width; x += 3)
                {
                    if (pixels[y * width + x].A < 128)
                        continue;

                    var origin = new Vector2(x, y) - center;
                    var destination = new Vector2(
                        MathF.CopySign(0.06f + 0.53f * random.NextSingle(), origin.X),
                        MathF.CopySign(0.05f + 0.54f * random.NextSingle(), origin.Y));
                    dots.Add(new TitleDot(origin, destination));
                }
            }

            roundTitles[i] = new RoundTitleArt(label, size, dots.ToArray());
        }
    }

    private void DrawRoundTitle()
    {
        if (roundTitle == RoundTitle.None)
            return;

        RoundTitleArt title = roundTitles[(int)roundTitle - 1];
        float scale = Math.Min(screenWidth * 0.48f / title.Size.X, screenHeight * 0.105f / title.Size.Y);
        float playbackTime = roundTitle == RoundTitle.GameOver
            ? RoundTitleDuration - roundTitleElapsed
            : roundTitleElapsed;
        float titleSeconds = RoundTitleHoldSeconds + RoundTitleGrowSeconds;
        if (playbackTime < titleSeconds)
        {
            float growth = Math.Clamp((playbackTime - RoundTitleHoldSeconds) / RoundTitleGrowSeconds, 0f, 1f);
            DrawCenteredHudText(title.Text, screenHeight / 2f,
                scale * MathHelper.SmoothStep(1f, RoundTitleBurstScale, growth));
            return;
        }

        float progress = Math.Clamp((playbackTime - titleSeconds) / RoundTitleBurstSeconds, 0f, 1f);
        float travel = progress * (2f - progress);
        float fade = 1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp((progress - 0.25f) / 0.75f, 0f, 1f));
        Color tint = Color.Lerp(Color.White, new Color(93, 220, 255), progress);
        tint.A = (byte)(255f * fade);
        int dotSize = Math.Max(1, (int)MathF.Round(3f * scale * RoundTitleBurstScale * (1f - 0.7f * progress)));
        var screenSize = new Vector2(screenWidth, screenHeight);
        Vector2 center = screenSize / 2f;
        foreach (TitleDot dot in title.Dots)
        {
            Vector2 offset = Vector2.Lerp(dot.Origin * (scale * RoundTitleBurstScale),
                dot.Destination * screenSize, travel);
            Vector2 position = center + offset;
            spriteBatch.Draw(pixel,
                new Rectangle((int)position.X - dotSize / 2, (int)position.Y - dotSize / 2, dotSize, dotSize), tint);
        }
    }
}
