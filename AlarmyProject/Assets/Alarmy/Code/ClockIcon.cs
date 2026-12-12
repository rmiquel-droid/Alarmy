using UnityEngine;

namespace Alarmy
{
    // A small white clock drawn in code for the app bar button, until the mod has real art.
    public static class ClockIcon
    {
        public static Texture2D Create()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - 15.5f, dy = y - 15.5f;
                    float radius = Mathf.Sqrt(dx * dx + dy * dy);

                    bool ring = radius >= 12f && radius <= 14.5f;
                    bool minuteHand = (x == 15 || x == 16) && y >= 16 && y <= 25;
                    bool hourHand = (y == 15 || y == 16) && x >= 16 && x <= 22;

                    texture.SetPixel(x, y, ring || minuteHand || hourHand ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            return texture;
        }
    }
}
