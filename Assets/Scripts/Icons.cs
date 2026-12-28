namespace TrackingCamera
{
    using System;
    using ModApi.Ui.Inspector;
    using UI.Xml;
    using UnityEngine;
    using UnityEngine.UI;

    /// <summary>Draws the mod's icons once and gives them to the game's UI under a path.</summary>
    internal static class Icons
    {
        private const string Prefix = "TrackingCamera/Sprites/";
        private const int Size = 128;

        private const string StockIcon = "Ui/Sprites/Common/IconSearch";

        /// <summary>For the game's layouts: the path of the tracking camera, or of a stock icon if it couldn't be drawn.</summary>
        public static string ViewPath => Get("View", IconArt.TrackingCamera) != null ? Prefix + "View" : StockIcon;

        public static Sprite Below => Get("Below", IconArt.Below);

        /// <param name="degrees">Clockwise from straight up.</param>
        public static Sprite Arrow(int degrees) => Get("Arrow" + degrees, (x, y) => IconArt.Arrow(x, y, degrees));

        /// <summary>
        /// A button for the inspector panel. The panel loads its icons only from the game's own files, where the
        /// drawn ones aren't, so the picture is put on the button once that exists.
        /// </summary>
        public static IconButtonModel Button(Sprite sprite, Action clicked, string tooltip)
        {
            var button = new IconButtonModel(sprite != null ? null : StockIcon, _ => clicked(), tooltip);
            if (sprite != null)
            {
                button.ElementCreated += element =>
                {
                    var image = element.GameObject.GetComponent<XmlElement>().GetElementByInternalId<Image>("image");
                    if (image != null)
                    {
                        image.sprite = sprite;
                    }
                };
            }

            return button;
        }

        /// <summary>Drawn at the first call. Null if that fails.</summary>
        private static Sprite Get(string name, Func<double, double, double> shape)
        {
            var path = Prefix + name;
            try
            {
                var database = XmlLayoutResourceDatabase.instance;
                if (database.GetResource<Sprite>(path) == null)
                {
                    database.AddResource(path, Draw(path, shape));
                }

                var sprite = database.GetResource<Sprite>(path);
                if (sprite != null)
                {
                    return sprite;
                }

                Log.Warning($"The icon {name} couldn't be registered: using a stock icon.");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Log.Warning($"The icon {name} couldn't be made: using a stock icon.");
            }

            return null;
        }

        private static Sprite Draw(string path, Func<double, double, double> shape)
        {
            var pixels = new Color32[Size * Size];
            for (var y = 0; y < Size; y++)
            {
                for (var x = 0; x < Size; x++)
                {
                    var alpha = shape((((x + 0.5) / Size) * 2.0) - 1.0, (((y + 0.5) / Size) * 2.0) - 1.0);
                    pixels[(y * Size) + x] = new Color32(255, 255, 255, (byte)Math.Round(alpha * 255.0));
                }
            }

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = path, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
            sprite.name = path;
            sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
            return sprite;
        }
    }
}
