using UnityEngine;

namespace AdaptiveDuelArena.Arena
{
    /// <summary>
    /// Generates clean procedural Cyber/Sci-Fi sprites without mutable static caches
    /// (Unity 6 domain-reload and UAL0010/UAL0013 safe).
    /// </summary>
    public static class ProceduralSpriteFactory
    {
        // Creates a seamless 256x256 cyber-panel tile texture for SpriteDrawMode.Tiled.
        public static Sprite GetFloorTileSprite()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.filterMode = FilterMode.Bilinear;

            Color baseDark = new Color(0.055f, 0.082f, 0.135f, 1f);
            Color panelFill = new Color(0.072f, 0.105f, 0.168f, 1f);
            Color seamColor = new Color(0.035f, 0.055f, 0.095f, 1f);
            Color subGrid = new Color(0.105f, 0.165f, 0.255f, 1f);
            Color nodeGlow = new Color(0.14f, 0.56f, 0.72f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Deterministic micro-grain for stone/metallic floor feel.
                    float grain = (Mathf.PerlinNoise(x * 0.09f, y * 0.09f) - 0.5f) * 0.018f;
                    Color c = panelFill;

                    // Outer tile bevel seam (every 256px = 4 world units).
                    bool isOuterSeam = x < 3 || y < 3 || x >= size - 3 || y >= size - 3;
                    bool isInnerHighlight = x == 4 || y == 4 || x == size - 5 || y == size - 5;

                    // Sub-tile grid lines (every 64px = 1 world unit).
                    bool isSubGrid = (x % 64 == 0) || (y % 64 == 0);

                    if (isOuterSeam)
                    {
                        c = seamColor;
                    }
                    else if (isInnerHighlight)
                    {
                        c = Color.Lerp(panelFill, subGrid, 0.55f);
                    }
                    else if (isSubGrid)
                    {
                        c = Color.Lerp(baseDark, subGrid, 0.75f);
                    }
                    else if ((x / 64 + y / 64) % 2 == 0)
                    {
                        c = Color.Lerp(baseDark, panelFill, 0.65f);
                    }

                    // Subtle glowing tech crosshairs at major tile intersections.
                    int distCorner = Mathf.Min(x, size - 1 - x) + Mathf.Min(y, size - 1 - y);
                    if (distCorner < 10)
                    {
                        float t = 1f - (distCorner / 10f);
                        c = Color.Lerp(c, nodeGlow, t * 0.45f);
                    }

                    c.r = Mathf.Clamp01(c.r + grain);
                    c.g = Mathf.Clamp01(c.g + grain);
                    c.b = Mathf.Clamp01(c.b + grain);
                    c.a = 1f;
                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            // 64 PPU => one 256px texture equals 4x4 world units when tiled.
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                64f,
                0,
                SpriteMeshType.FullRect
            );
        }

        // Creates a beveled cyber-stone obstacle pillar sprite.
        public static Sprite GetCoverPillarSprite()
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            Color border = new Color(0.04f, 0.06f, 0.11f, 1f);
            Color body = new Color(0.14f, 0.19f, 0.28f, 1f);
            Color topFace = new Color(0.19f, 0.25f, 0.36f, 1f);
            Color neonTrim = new Color(0.22f, 0.78f, 0.92f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edgeDist = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    Color c;

                    if (edgeDist < 4)
                    {
                        c = border;
                    }
                    else if (edgeDist < 7)
                    {
                        c = Color.Lerp(body, neonTrim, 0.72f);
                    }
                    else if (edgeDist < 18)
                    {
                        c = body;
                    }
                    else if (edgeDist < 21)
                    {
                        c = Color.Lerp(topFace, neonTrim, 0.28f);
                    }
                    else
                    {
                        float shade = (y / (float)size) * 0.06f;
                        c = new Color(topFace.r + shade, topFace.g + shade, topFace.b + shade, 1f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size,
                0,
                SpriteMeshType.FullRect,
                new Vector4(10f, 10f, 10f, 10f)
            );
        }

        // Creates a sleek dark perimeter wall sprite with a cyan trim strip.
        public static Sprite GetWallSprite()
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color wallBase = new Color(0.08f, 0.13f, 0.22f, 1f);
            Color wallEdge = new Color(0.18f, 0.82f, 0.96f, 1f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool isBorder = x < 2 || y < 2 || x >= size - 2 || y >= size - 2;
                    tex.SetPixel(x, y, isBorder ? wallEdge : wallBase);
                }
            }

            tex.Apply();
            return Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size,
                0,
                SpriteMeshType.FullRect,
                new Vector4(4f, 4f, 4f, 4f)
            );
        }

        // Creates a directional top-down duelist sprite pointing along +X.
        public static Sprite CreateDuelistSprite(Color primary, Color accent, bool isBoss)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            Vector2 center = new Vector2(size * 0.48f, size * 0.5f);
            float bodyRadius = isBoss ? size * 0.36f : size * 0.31f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float dist = p.magnitude;
                    Color c = Color.clear;

                    // Directional turret/visor pointing right (+X).
                    bool inBarrel = p.x > bodyRadius * 0.35f && p.x < bodyRadius * 1.28f && Mathf.Abs(p.y) < (isBoss ? 11f : 8f);
                    if (inBarrel)
                    {
                        float tipT = Mathf.InverseLerp(bodyRadius * 0.35f, bodyRadius * 1.28f, p.x);
                        c = Color.Lerp(primary, accent, tipT * 0.85f);
                    }

                    // Main armored circular chassis.
                    if (dist <= bodyRadius)
                    {
                        float norm = dist / bodyRadius;
                        if (norm > 0.86f)
                        {
                            c = Color.Lerp(primary, Color.black, 0.5f);
                        }
                        else if (norm > 0.72f)
                        {
                            c = accent;
                        }
                        else if (norm < 0.34f)
                        {
                            c = Color.Lerp(accent, Color.white, 0.45f);
                        }
                        else
                        {
                            c = primary;
                        }
                    }

                    // Soft outer glow halo for readability on dark cyber floor.
                    if (c.a < 0.01f && dist > bodyRadius && dist < bodyRadius + 10f)
                    {
                        float glow = 1f - ((dist - bodyRadius) / 10f);
                        c = new Color(accent.r, accent.g, accent.b, glow * glow * 0.35f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.8f);
        }

        // Creates a glowing circular energy projectile sprite.
        public static Sprite CreateProjectileSprite(Color core, Color glow)
        {
            const int size = 32;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float maxR = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    if (d >= 1f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (d < 0.45f)
                    {
                        tex.SetPixel(x, y, core);
                    }
                    else
                    {
                        float alpha = 1f - Mathf.InverseLerp(0.45f, 1f, d);
                        tex.SetPixel(x, y, new Color(glow.r, glow.g, glow.b, alpha * alpha));
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        // Creates a subtle glowing tactical arena ring decal.
        public static Sprite CreateRingSprite(Color ringColor)
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float diff = Mathf.Abs(Vector2.Distance(new Vector2(x, y), center) - radius);
                    if (diff < 6f)
                    {
                        float a = 1f - (diff / 6f);
                        tex.SetPixel(x, y, new Color(ringColor.r, ringColor.g, ringColor.b, a * ringColor.a));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.1f);
        }

        // Solid white 4x4 sprite used for UI bars and panels.
        public static Sprite GetWhiteSprite()
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        }

        // Creates a bold, immediately readable badge sprite for positive power-ups and warning traps.
        // iconKind: 0=Clone, 1=Health(+), 2=DoubleDamage(>>), 3=Speed/Shield, 4=Trap(!), 5=SelfDamage(X)
        public static Sprite CreatePowerUpBadgeSprite(Color primary, Color rimColor, bool isTrap, int iconKind)
        {
            const int size = 96;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float outerR = size * 0.44f;
            Color darkCore = isTrap ? new Color(0.14f, 0.03f, 0.10f, 1f) : new Color(0.05f, 0.11f, 0.18f, 1f);
            Color symbolColor = isTrap ? new Color(1f, 0.88f, 0.35f, 1f) : Color.white;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float nx = p.x / outerR;
                    float ny = p.y / outerR;
                    float dist = p.magnitude;

                    // Traps use a sharp diamond hazard silhouette; positive power-ups use a glowing orb.
                    float shapeMetric = isTrap ? (Mathf.Abs(nx) + Mathf.Abs(ny)) : (dist / outerR);
                    Color c = Color.clear;

                    if (shapeMetric <= 1.0f)
                    {
                        if (shapeMetric > 0.82f)
                        {
                            c = rimColor;
                        }
                        else if (shapeMetric > 0.68f)
                        {
                            c = primary;
                        }
                        else
                        {
                            c = Color.Lerp(darkCore, primary, 0.35f);
                        }

                        if (IsInsideBadgeSymbol(nx, ny, iconKind))
                        {
                            c = symbolColor;
                        }
                    }
                    else if (shapeMetric < 1.18f)
                    {
                        float glow = 1f - Mathf.InverseLerp(1.0f, 1.18f, shapeMetric);
                        c = new Color(rimColor.r, rimColor.g, rimColor.b, glow * glow * 0.55f);
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size * 0.68f);
        }

        private static bool IsInsideBadgeSymbol(float nx, float ny, int iconKind)
        {
            switch (iconKind)
            {
                case 0: // Clone: two twin circles side-by-side
                    return Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.22f, 0f)) < 0.19f
                        || Vector2.Distance(new Vector2(nx, ny), new Vector2(0.22f, 0f)) < 0.19f;
                case 1: // Extra Health: bold '+' cross
                    return (Mathf.Abs(nx) < 0.14f && Mathf.Abs(ny) < 0.42f)
                        || (Mathf.Abs(ny) < 0.14f && Mathf.Abs(nx) < 0.42f);
                case 2: // Double Damage: stacked upward chevrons
                    bool upper = Mathf.Abs((ny - 0.12f) + Mathf.Abs(nx) * 0.85f) < 0.10f && Mathf.Abs(nx) < 0.38f;
                    bool lower = Mathf.Abs((ny + 0.16f) + Mathf.Abs(nx) * 0.85f) < 0.10f && Mathf.Abs(nx) < 0.38f;
                    return upper || lower;
                case 3: // Speed / Shield: hollow diamond ring
                    float d = Mathf.Abs(nx) + Mathf.Abs(ny);
                    return d > 0.24f && d < 0.44f;
                case 4: // Control Trap: exclamation mark '!'
                    bool bar = Mathf.Abs(nx) < 0.11f && ny > -0.04f && ny < 0.42f;
                    bool dot = Vector2.Distance(new Vector2(nx, ny), new Vector2(0f, -0.28f)) < 0.12f;
                    return bar || dot;
                default: // Self-Damage Hazard: bold 'X'
                    return (Mathf.Abs(nx - ny) < 0.14f || Mathf.Abs(nx + ny) < 0.14f)
                        && Mathf.Abs(nx) < 0.36f && Mathf.Abs(ny) < 0.36f;
            }
        }
    }
}
