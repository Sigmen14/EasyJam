using System.Collections.Generic;
using UnityEngine;

namespace TheLastGift.Packing
{
    /// <summary>
    /// Creates a consistent set of hand-drawn Christmas item sprites at runtime.
    /// The generated illustrations are presentation-only: GiftDefinition names,
    /// footprints, rotation rules and serialized custom sprites remain unchanged.
    /// </summary>
    internal static class GiftIllustrationFactory
    {
        private const int Size = 192;
        private static readonly Dictionary<Texture2D, Color32[]> CanvasPixels =
            new Dictionary<Texture2D, Color32[]>();
        private static Sprite teddyBearSprite;
        private static Sprite bookSprite;
        private static Sprite scarfSprite;
        private static Sprite toyCarSprite;
        private static Sprite mugSprite;
        private static Sprite dollSprite;
        private static Sprite sweetsSprite;
        private static Sprite giftBoxSprite;
        private static Sprite trainSprite;
        private static Sprite snowGlobeSprite;

        public static Sprite CreateForName(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return null;

            string key = displayName.Trim().ToLowerInvariant();

            if (key.Contains("мишка") || key.Contains("bear") || key.Contains("teddy"))
                return teddyBearSprite != null ? teddyBearSprite : (teddyBearSprite = CreateTeddyBear());
            if (key.Contains("книга") || key.Contains("book"))
                return bookSprite != null ? bookSprite : (bookSprite = CreateBook());
            if (key.Contains("шарф") || key.Contains("scarf"))
                return scarfSprite != null ? scarfSprite : (scarfSprite = CreateScarf());
            if (key.Contains("машин") || key.Contains("автомоб") || key.Contains("car"))
                return toyCarSprite != null ? toyCarSprite : (toyCarSprite = CreateToyCar());
            if (key.Contains("круж") || key.Contains("чаш") || key.Contains("mug"))
                return mugSprite != null ? mugSprite : (mugSprite = CreateMug());
            if (key.Contains("кукл") || key.Contains("doll"))
                return dollSprite != null ? dollSprite : (dollSprite = CreateDoll());
            if (key.Contains("леден") || key.Contains("сладост") || key.Contains("конфет") || key.Contains("candy") || key.Contains("sweet") || key.Contains("lollipop"))
                return sweetsSprite != null ? sweetsSprite : (sweetsSprite = CreateSweets());
            if (key.Contains("подар") || key.Contains("коробк") || key.Contains("gift") || key.Contains("present") || key.Contains("box"))
                return giftBoxSprite != null ? giftBoxSprite : (giftBoxSprite = CreateGiftBox());
            if (key.Contains("поезд") || key.Contains("train"))
                return trainSprite != null ? trainSprite : (trainSprite = CreateTrain());
            if (key.Contains("шар") || key.Contains("globe"))
                return snowGlobeSprite != null ? snowGlobeSprite : (snowGlobeSprite = CreateSnowGlobe());

            return null;
        }

        private static Sprite CreateTeddyBear()
        {
            var t = CreateCanvas(Size, Size, "Gift_TeddyBear");
            var outline = new Color32(75, 43, 30, 255);
            var fur = new Color32(193, 119, 60, 255);
            var furLight = new Color32(229, 164, 94, 255);
            var cream = new Color32(249, 218, 174, 255);
            var red = new Color32(164, 43, 48, 255);
            var gold = new Color32(244, 191, 91, 255);

            SoftShadow(t, 96, 17, 61, 11);
            Ellipse(t, 42, 30, 91, 91, outline);
            Ellipse(t, 101, 30, 150, 91, outline);
            Ellipse(t, 47, 35, 86, 85, fur);
            Ellipse(t, 106, 35, 145, 85, fur);
            Ellipse(t, 54, 43, 78, 74, furLight);
            Ellipse(t, 113, 43, 137, 74, furLight);

            Ellipse(t, 48, 31, 144, 120, outline);
            Ellipse(t, 55, 37, 137, 114, fur);
            Ellipse(t, 62, 42, 128, 105, furLight);
            Ellipse(t, 25, 68, 78, 117, outline);
            Ellipse(t, 114, 68, 167, 117, outline);
            Ellipse(t, 30, 73, 73, 111, fur);
            Ellipse(t, 119, 73, 162, 111, fur);
            Ellipse(t, 49, 18, 91, 53, outline);
            Ellipse(t, 101, 18, 143, 53, outline);
            Ellipse(t, 54, 23, 86, 48, furLight);
            Ellipse(t, 106, 23, 138, 48, furLight);

            Circle(t, 62, 104, 43, outline);
            Circle(t, 96, 104, 45, outline);
            Circle(t, 130, 104, 43, outline);
            Circle(t, 62, 106, 37, fur);
            Circle(t, 96, 108, 40, furLight);
            Circle(t, 130, 106, 37, fur);

            Ellipse(t, 75, 76, 118, 112, cream);
            Circle(t, 81, 117, 5, outline);
            Circle(t, 111, 117, 5, outline);
            Circle(t, 82, 119, 2, Color.white);
            Circle(t, 112, 119, 2, Color.white);
            Ellipse(t, 86, 88, 106, 103, new Color32(255, 239, 211, 255));
            Triangle(t, 96, 95, 88, 102, 104, 102, outline, outline);
            Line(t, 96, 101, 96, 109, 2, outline);
            Line(t, 96, 108, 87, 113, 2, outline);
            Line(t, 96, 108, 105, 113, 2, outline);

            Line(t, 53, 83, 139, 83, 11, outline);
            Line(t, 53, 83, 139, 83, 7, red);
            Line(t, 88, 80, 78, 62, 6, red);
            Line(t, 104, 80, 116, 62, 6, red);
            Circle(t, 96, 80, 8, gold);
            Star(t, 96, 80, 7, 3, gold, outline);
            return Finish(t, "Плюшевый мишка");
        }

        private static Sprite CreateBook()
        {
            var t = CreateCanvas(Size, Size, "Gift_ChristmasBook");
            var outline = new Color32(35, 53, 43, 255);
            var green = new Color32(31, 100, 72, 255);
            var greenLight = new Color32(53, 133, 94, 255);
            var gold = new Color32(244, 190, 83, 255);
            var cream = new Color32(251, 229, 184, 255);
            var red = new Color32(161, 48, 47, 255);

            SoftShadow(t, 100, 19, 67, 10);
            RoundRect(t, 37, 33, 155, 159, 14, outline);
            RoundRect(t, 31, 39, 148, 166, 12, red);
            RoundRect(t, 37, 43, 151, 164, 10, outline);
            RoundRect(t, 42, 47, 147, 159, 8, green);
            RoundRect(t, 47, 52, 141, 153, 5, greenLight);
            Rect(t, 37, 44, 49, 158, gold);
            Rect(t, 42, 48, 45, 154, new Color32(255, 224, 135, 255));
            Rect(t, 49, 42, 144, 47, gold);
            Rect(t, 49, 155, 144, 160, gold);
            Line(t, 58, 60, 131, 60, 2, gold);
            Line(t, 58, 145, 130, 145, 2, gold);
            Star(t, 94, 103, 39, 17, gold, outline);
            Circle(t, 94, 103, 8, cream);
            Snowflake(t, 94, 103, 24, cream);
            Line(t, 53, 36, 76, 20, 5, red);
            Triangle(t, 54, 38, 73, 20, 80, 39, red, outline);
            return Finish(t, "Рождественская книга");
        }

        private static Sprite CreateScarf()
        {
            var t = CreateCanvas(Size, Size, "Gift_KnittedScarf");
            var outline = new Color32(82, 37, 39, 255);
            var red = new Color32(165, 48, 54, 255);
            var redLight = new Color32(205, 76, 72, 255);
            var cream = new Color32(247, 220, 178, 255);
            var gold = new Color32(239, 185, 90, 255);

            SoftShadow(t, 96, 15, 58, 9);
            Line(t, 50, 132, 140, 132, 29, outline);
            Line(t, 50, 132, 140, 132, 22, red);
            Line(t, 55, 139, 137, 139, 5, redLight);
            Line(t, 52, 125, 141, 125, 4, gold);
            Line(t, 53, 132, 137, 132, 3, cream);

            RoundRect(t, 36, 22, 79, 145, 15, outline);
            RoundRect(t, 42, 27, 73, 141, 12, red);
            RoundRect(t, 115, 21, 158, 130, 15, outline);
            RoundRect(t, 121, 26, 152, 126, 12, redLight);
            for (int y = 44; y < 130; y += 26)
            {
                Rect(t, 42, y, 73, y + 5, gold);
                Rect(t, 121, y, 152, y + 5, cream);
            }
            Line(t, 42, 32, 73, 32, 4, cream);
            Line(t, 121, 31, 152, 31, 4, gold);
            for (int x = 45; x <= 70; x += 7)
            {
                Line(t, x, 20, x + 2, 8, 2, cream);
                Line(t, 124 + (x - 45), 19, 126 + (x - 45), 7, 2, gold);
            }
            return Finish(t, "Вязаный шарф");
        }

        private static Sprite CreateToyCar()
        {
            var t = CreateCanvas(Size, Size, "Gift_ToyCar");
            var outline = new Color32(44, 39, 38, 255);
            var red = new Color32(173, 45, 42, 255);
            var redLight = new Color32(224, 72, 55, 255);
            var window = new Color32(104, 171, 190, 255);
            var gold = new Color32(245, 181, 77, 255);
            var tire = new Color32(40, 42, 45, 255);

            SoftShadow(t, 98, 20, 73, 12);
            Circle(t, 53, 57, 22, outline);
            Circle(t, 53, 57, 16, tire);
            Circle(t, 53, 57, 9, gold);
            Circle(t, 139, 57, 22, outline);
            Circle(t, 139, 57, 16, tire);
            Circle(t, 139, 57, 9, gold);

            RoundRect(t, 18, 59, 174, 113, 18, outline);
            RoundRect(t, 23, 64, 169, 108, 15, red);
            RoundRect(t, 46, 97, 134, 148, 18, outline);
            RoundRect(t, 51, 101, 130, 143, 15, redLight);
            RoundRect(t, 57, 105, 94, 139, 7, window);
            RoundRect(t, 99, 105, 124, 139, 7, window);
            Rect(t, 95, 104, 99, 144, gold);
            Line(t, 27, 90, 161, 90, 3, gold);
            RoundRect(t, 21, 70, 32, 83, 4, gold);
            RoundRect(t, 161, 70, 172, 83, 4, gold);
            Line(t, 24, 62, 167, 62, 3, new Color32(255, 175, 143, 255));
            return Finish(t, "Игрушечная машинка");
        }

        private static Sprite CreateMug()
        {
            var t = CreateCanvas(Size, Size, "Gift_ChristmasMug");
            var outline = new Color32(82, 52, 44, 255);
            var cream = new Color32(248, 229, 193, 255);
            var creamLight = new Color32(255, 246, 220, 255);
            var red = new Color32(165, 48, 48, 255);
            var green = new Color32(35, 107, 73, 255);
            var gold = new Color32(239, 185, 90, 255);
            var cocoa = new Color32(105, 60, 39, 255);

            SoftShadow(t, 93, 18, 60, 10);
            Ellipse(t, 115, 75, 180, 139, outline);
            Ellipse(t, 123, 82, 173, 132, cream);
            RoundRect(t, 33, 41, 143, 151, 24, outline);
            RoundRect(t, 39, 47, 137, 145, 21, cream);
            Ellipse(t, 39, 129, 137, 158, outline);
            Ellipse(t, 45, 134, 131, 153, creamLight);
            Ellipse(t, 48, 136, 128, 150, cocoa);
            Ellipse(t, 59, 139, 84, 148, creamLight);
            Circle(t, 96, 144, 10, creamLight);
            Rect(t, 41, 102, 135, 107, red);
            Rect(t, 41, 94, 135, 99, gold);
            Line(t, 83, 160, 76, 175, 3, cream);
            Line(t, 96, 160, 97, 180, 3, cream);
            Line(t, 108, 160, 116, 174, 3, cream);
            Ellipse(t, 58, 67, 84, 91, green);
            Ellipse(t, 108, 67, 134, 91, green);
            Circle(t, 96, 78, 11, red);
            Circle(t, 96, 78, 5, gold);
            return Finish(t, "Праздничная кружка");
        }

        private static Sprite CreateDoll()
        {
            var t = CreateCanvas(Size, Size, "Gift_Ragdoll");
            var outline = new Color32(75, 45, 38, 255);
            var hair = new Color32(160, 80, 42, 255);
            var hairLight = new Color32(204, 117, 59, 255);
            var skin = new Color32(255, 211, 165, 255);
            var dress = new Color32(164, 48, 55, 255);
            var cream = new Color32(250, 229, 194, 255);
            var gold = new Color32(240, 182, 91, 255);

            SoftShadow(t, 98, 16, 53, 9);
            Circle(t, 55, 124, 26, outline);
            Circle(t, 137, 124, 26, outline);
            Circle(t, 55, 124, 21, hair);
            Circle(t, 137, 124, 21, hair);
            Ellipse(t, 63, 90, 129, 165, outline);
            Ellipse(t, 68, 95, 124, 160, hair);
            Ellipse(t, 73, 99, 120, 157, hairLight);

            Line(t, 70, 72, 50, 39, 12, outline);
            Line(t, 70, 72, 50, 39, 8, skin);
            Line(t, 122, 72, 143, 39, 12, outline);
            Line(t, 122, 72, 143, 39, 8, skin);
            Circle(t, 48, 34, 11, outline);
            Circle(t, 48, 34, 7, dress);
            Circle(t, 145, 34, 11, outline);
            Circle(t, 145, 34, 7, dress);

            Triangle(t, 96, 106, 44, 27, 148, 27, outline, outline);
            Triangle(t, 96, 101, 49, 33, 143, 33, dress, dress);
            Triangle(t, 96, 92, 83, 36, 109, 36, cream, cream);
            Line(t, 64, 77, 39, 60, 8, outline);
            Line(t, 64, 77, 39, 60, 5, skin);
            Line(t, 128, 77, 153, 60, 8, outline);
            Line(t, 128, 77, 153, 60, 5, skin);
            Circle(t, 37, 58, 7, skin);
            Circle(t, 155, 58, 7, skin);

            Circle(t, 96, 137, 30, outline);
            Circle(t, 96, 137, 25, skin);
            Ellipse(t, 72, 144, 120, 177, outline);
            Ellipse(t, 77, 149, 115, 173, hairLight);
            Circle(t, 85, 139, 3, outline);
            Circle(t, 107, 139, 3, outline);
            Circle(t, 78, 128, 6, new Color32(238, 131, 112, 255));
            Circle(t, 114, 128, 6, new Color32(238, 131, 112, 255));
            Line(t, 90, 124, 102, 124, 2, outline);
            return Finish(t, "Рождественская кукла");
        }

        private static Sprite CreateSweets()
        {
            // One clear, recognizable Christmas candy cane (J-shaped),
            // replacing the previous pile of unrelated sweets.
            var t = CreateCanvas(Size, Size, "Gift_ChristmasSweets");
            var outline = new Color32(76, 47, 37, 255);
            var cream = new Color32(255, 237, 204, 255);
            var creamHighlight = new Color32(255, 250, 230, 255);
            var red = new Color32(194, 46, 47, 255);

            SoftShadow(t, 96, 12, 48, 7);

            // Draw one continuous tube with a dark chocolate outline and
            // a warm ivory centre. The rounded line joins keep the hook smooth.
            Line(t, 72, 18, 72, 108, 16, outline);
            Line(t, 72, 108, 72, 128, 16, outline);
            Line(t, 72, 128, 82, 146, 16, outline);
            Line(t, 82, 146, 100, 155, 16, outline);
            Line(t, 100, 155, 122, 153, 16, outline);
            Line(t, 122, 153, 139, 138, 16, outline);
            Line(t, 139, 138, 146, 119, 16, outline);
            Line(t, 146, 119, 145, 103, 16, outline);

            Line(t, 72, 18, 72, 108, 12, cream);
            Line(t, 72, 108, 72, 128, 12, cream);
            Line(t, 72, 128, 82, 146, 12, cream);
            Line(t, 82, 146, 100, 155, 12, cream);
            Line(t, 100, 155, 122, 153, 12, cream);
            Line(t, 122, 153, 139, 138, 12, cream);
            Line(t, 139, 138, 146, 119, 12, cream);
            Line(t, 146, 119, 145, 103, 12, cream);

            // Diagonal red bands on the straight stem.
            Line(t, 60, 25, 84, 37, 4, red);
            Line(t, 60, 48, 84, 60, 4, red);
            Line(t, 60, 71, 84, 83, 4, red);
            Line(t, 60, 94, 84, 106, 4, red);

            // One diagonal stripe at the start of the bend.
            Line(t, 68, 142, 86, 132, 4, red);

            // Four cross-stripes follow the bend of the cane.
            // Each stripe is perpendicular to the local direction of the tube:
            // almost vertical on the top of the hook, then gradually turning
            // diagonal, and becoming nearly horizontal only at the very tip.
            Line(t, 99, 148, 101, 162, 3, red);
            Line(t, 119, 146, 125, 160, 3, red);
            Line(t, 133, 134, 145, 142, 3, red);
            Line(t, 139, 118, 153, 120, 3, red);

            // A restrained glossy edge gives the candy a rounded finish.
            Line(t, 67, 31, 67, 97, 1, creamHighlight);
            return Finish(t, "Рождественские сладости");
        }

        private static Sprite CreateGiftBox()
        {
            var t = CreateCanvas(Size, Size, "Gift_WrappedPresent");
            var outline = new Color32(75, 39, 34, 255);
            var red = new Color32(169, 43, 48, 255);
            var redLight = new Color32(213, 67, 61, 255);
            var gold = new Color32(246, 191, 82, 255);
            var goldLight = new Color32(255, 225, 143, 255);

            SoftShadow(t, 96, 18, 66, 11);
            RoundRect(t, 31, 36, 160, 130, 12, outline);
            RoundRect(t, 37, 42, 154, 126, 9, red);
            Rect(t, 92, 42, 107, 126, gold);
            Rect(t, 96, 42, 103, 126, goldLight);
            Rect(t, 37, 72, 154, 83, gold);
            Rect(t, 37, 75, 154, 80, goldLight);
            RoundRect(t, 28, 118, 163, 145, 9, outline);
            RoundRect(t, 33, 122, 158, 142, 7, redLight);
            Rect(t, 92, 123, 107, 142, gold);
            Ellipse(t, 65, 143, 105, 177, outline);
            Ellipse(t, 68, 147, 101, 174, redLight);
            Ellipse(t, 91, 143, 133, 177, outline);
            Ellipse(t, 95, 147, 129, 174, redLight);
            Ellipse(t, 85, 145, 108, 166, gold);
            Triangle(t, 68, 142, 43, 163, 73, 171, red, outline);
            Triangle(t, 128, 142, 153, 163, 123, 171, red, outline);
            Circle(t, 96, 151, 8, goldLight);
            Star(t, 96, 93, 16, 7, goldLight, outline);
            return Finish(t, "Подарочная коробка");
        }

        private static Sprite CreateTrain()
        {
            var t = CreateCanvas(384, 192, "Gift_Train_Illustration");
            var outline = new Color32(48, 29, 27, 255);
            var red = new Color32(171, 37, 34, 255);
            var redLight = new Color32(218, 59, 43, 255);
            var blue = new Color32(32, 91, 128, 255);
            var blueLight = new Color32(59, 143, 177, 255);
            var gold = new Color32(226, 160, 52, 255);
            var goldLight = new Color32(255, 215, 121, 255);
            var wood = new Color32(104, 60, 39, 255);
            var coal = new Color32(44, 44, 49, 255);

            SoftShadow(t, 190, 18, 150, 12);
            Rect(t, 19, 54, 112, 97, outline);
            Rect(t, 23, 58, 108, 94, red);
            Rect(t, 23, 58, 108, 65, blue);
            Rect(t, 20, 92, 113, 100, gold);
            Rect(t, 25, 100, 105, 109, wood);
            Circle(t, 38, 54, 13, coal);
            Circle(t, 68, 54, 14, coal);
            Circle(t, 98, 54, 13, coal);
            Rect(t, 128, 57, 197, 108, outline);
            Rect(t, 133, 62, 192, 106, red);
            Rect(t, 124, 106, 202, 114, wood);
            Rect(t, 119, 114, 206, 120, blue);
            Rect(t, 184, 72, 315, 103, outline);
            Circle(t, 190, 87, 17, outline);
            Circle(t, 309, 87, 17, outline);
            Rect(t, 188, 75, 310, 100, redLight);
            Circle(t, 190, 87, 12, redLight);
            Circle(t, 309, 87, 12, redLight);
            Rect(t, 218, 75, 225, 101, gold);
            Rect(t, 271, 75, 279, 101, gold);
            Rect(t, 279, 100, 294, 124, gold);
            Circle(t, 330, 87, 12, outline);
            Circle(t, 330, 87, 8, gold);
            Wheel(t, 42, 49, 16, outline, gold, red);
            Wheel(t, 89, 49, 16, outline, gold, red);
            Wheel(t, 205, 47, 19, outline, gold, red);
            Wheel(t, 255, 47, 19, outline, gold, red);
            Wheel(t, 302, 47, 19, outline, gold, red);
            Line(t, 205, 47, 255, 47, 4, goldLight);
            Line(t, 255, 47, 302, 47, 4, goldLight);
            Star(t, 163, 80, 9, 4, goldLight, outline);
            textureFix(t);
            return Finish(t, "Игрушечный поезд");
        }

        private static Sprite CreateSnowGlobe()
        {
            const int size = 160;
            var t = CreateCanvas(size, size, "Gift_Snow_Globe_Illustration");
            var outline = new Color32(34, 52, 66, 255);
            var gold = new Color32(224, 159, 53, 255);
            var goldLight = new Color32(255, 217, 126, 255);
            var red = new Color32(166, 35, 34, 255);
            var blue = new Color32(83, 171, 213, 255);
            var snow = new Color32(245, 250, 252, 255);
            var green = new Color32(19, 101, 73, 255);

            SoftShadow(t, 80, 9, 57, 8);
            Rect(t, 30, 13, 130, 42, outline);
            Rect(t, 34, 16, 126, 38, red);
            Rect(t, 27, 10, 133, 18, gold);
            Rect(t, 33, 12, 127, 15, goldLight);
            Circle(t, 80, 91, 61, outline);
            Circle(t, 80, 91, 56, blue);
            Circle(t, 80, 91, 51, new Color32(98, 187, 224, 255));
            Ellipse(t, 38, 52, 122, 76, snow);
            Rect(t, 76, 54, 84, 68, new Color32(104, 61, 34, 255));
            Triangle(t, 80, 119, 53, 73, 107, 73, green, outline);
            Triangle(t, 80, 105, 46, 61, 114, 61, new Color32(14, 87, 64, 255), outline);
            Triangle(t, 80, 91, 39, 49, 121, 49, new Color32(13, 78, 59, 255), outline);
            Line(t, 61, 86, 73, 92, 3, snow);
            Line(t, 84, 99, 100, 91, 3, snow);
            Circle(t, 68, 88, 4, red);
            Circle(t, 91, 79, 4, goldLight);
            Circle(t, 79, 105, 4, goldLight);
            Star(t, 80, 124, 8, 4, goldLight, outline);
            Snowflake(t, 48, 105, 9, snow);
            Snowflake(t, 112, 101, 8, snow);
            Snowflake(t, 117, 78, 5, snow);
            Line(t, 42, 119, 49, 133, 3, new Color32(235, 250, 255, 220));
            return Finish(t, "Снежный шар");
        }

        private static Texture2D CreateCanvas(int width, int height, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(0, 0, 0, 0);
            CanvasPixels[texture] = pixels;
            return texture;
        }

        private static void textureFix(Texture2D t)
        {
            // Reserve a small transparent gutter around the wide locomotive sprite.
            // Transparent pixels already exist there; applying happens in Finish.
        }

        private static Sprite Finish(Texture2D texture, string spriteName)
        {
            Color32[] pixels;
            if (CanvasPixels.TryGetValue(texture, out pixels))
            {
                texture.SetPixels32(pixels);
                CanvasPixels.Remove(texture);
            }
            texture.Apply(false, true);
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
            sprite.name = spriteName;
            return sprite;
        }

        private static void SoftShadow(Texture2D t, int cx, int cy, int rx, int ry)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                float dx = (x - cx) / Mathf.Max(1f, rx);
                float dy = (y - cy) / Mathf.Max(1f, ry);
                float distance = dx * dx + dy * dy;
                if (distance > 1f) continue;
                byte alpha = (byte)Mathf.RoundToInt(54f * (1f - distance) * (1f - distance));
                Pixel(t, x, y, new Color32(54, 36, 28, alpha));
            }
        }

        private static void RoundRect(Texture2D t, int x0, int y0, int x1, int y1, int radius, Color32 color)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int nx = Mathf.Clamp(x, x0 + radius, x1 - radius);
                int ny = Mathf.Clamp(y, y0 + radius, y1 - radius);
                int dx = x - nx;
                int dy = y - ny;
                if (dx * dx + dy * dy <= radius * radius)
                    Pixel(t, x, y, color);
            }
        }

        private static void Rect(Texture2D t, int x0, int y0, int x1, int y1, Color32 color)
        {
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                Pixel(t, x, y, color);
        }

        private static void Circle(Texture2D t, int cx, int cy, int radius, Color32 color)
        {
            int r2 = radius * radius;
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
            {
                int dx = x - cx;
                int dy = y - cy;
                if (dx * dx + dy * dy <= r2)
                    Pixel(t, x, y, color);
            }
        }

        private static void Ellipse(Texture2D t, int x0, int y0, int x1, int y1, Color32 color)
        {
            float cx = (x0 + x1) * 0.5f;
            float cy = (y0 + y1) * 0.5f;
            float rx = Mathf.Max(1f, (x1 - x0) * 0.5f);
            float ry = Mathf.Max(1f, (y1 - y0) * 0.5f);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                if (dx * dx + dy * dy <= 1f)
                    Pixel(t, x, y, color);
            }
        }

        private static void Triangle(Texture2D t, int ax, int ay, int bx, int by, int cx, int cy,
            Color32 fill, Color32 outline)
        {
            float area = Edge(ax, ay, bx, by, cx, cy);
            for (int y = Mathf.Min(ay, Mathf.Min(by, cy)); y <= Mathf.Max(ay, Mathf.Max(by, cy)); y++)
            for (int x = Mathf.Min(ax, Mathf.Min(bx, cx)); x <= Mathf.Max(ax, Mathf.Max(bx, cx)); x++)
            {
                float e1 = Edge(ax, ay, bx, by, x, y);
                float e2 = Edge(bx, by, cx, cy, x, y);
                float e3 = Edge(cx, cy, ax, ay, x, y);
                if ((area >= 0f && e1 >= 0f && e2 >= 0f && e3 >= 0f)
                    || (area < 0f && e1 <= 0f && e2 <= 0f && e3 <= 0f))
                    Pixel(t, x, y, fill);
            }
            Line(t, ax, ay, bx, by, 2, outline);
            Line(t, bx, by, cx, cy, 2, outline);
            Line(t, cx, cy, ax, ay, 2, outline);
        }

        private static float Edge(int ax, int ay, int bx, int by, int px, int py)
        {
            return (px - ax) * (by - ay) - (py - ay) * (bx - ax);
        }

        private static void Line(Texture2D t, int x0, int y0, int x1, int y1, int thickness, Color32 color)
        {
            int dx = x1 - x0;
            int dy = y1 - y0;
            int steps = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
            if (steps == 0)
            {
                Circle(t, x0, y0, thickness, color);
                return;
            }

            for (int i = 0; i <= steps; i++)
            {
                float amount = i / (float)steps;
                int x = Mathf.RoundToInt(x0 + dx * amount);
                int y = Mathf.RoundToInt(y0 + dy * amount);
                Circle(t, x, y, thickness, color);
            }
        }

        private static void Wheel(Texture2D t, int x, int y, int radius,
            Color32 outline, Color32 rim, Color32 fill)
        {
            Circle(t, x, y, radius, outline);
            Circle(t, x, y, radius - 3, rim);
            Circle(t, x, y, radius - 6, fill);
            Circle(t, x, y, 3, new Color32(255, 218, 124, 255));
        }

        private static void Star(Texture2D t, int cx, int cy, int outer, int inner,
            Color32 fill, Color32 outline)
        {
            Vector2[] points = new Vector2[10];
            for (int i = 0; i < points.Length; i++)
            {
                float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                float radius = i % 2 == 0 ? outer : inner;
                points[i] = new Vector2(cx + Mathf.Cos(angle) * radius, cy + Mathf.Sin(angle) * radius);
            }

            for (int i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % points.Length];
                Triangle(t, cx, cy, Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y),
                    Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), fill, outline);
            }
        }

        private static void Snowflake(Texture2D t, int cx, int cy, int radius, Color32 color)
        {
            Line(t, cx - radius, cy, cx + radius, cy, 1, color);
            Line(t, cx, cy - radius, cx, cy + radius, 1, color);
            Line(t, cx - radius / 2, cy - radius / 2, cx + radius / 2, cy + radius / 2, 1, color);
            Line(t, cx - radius / 2, cy + radius / 2, cx + radius / 2, cy - radius / 2, 1, color);
            Circle(t, cx, cy, 2, color);
        }

        private static void Pixel(Texture2D t, int x, int y, Color32 color)
        {
            if (x < 0 || x >= t.width || y < 0 || y >= t.height)
                return;
            Color32[] pixels;
            if (CanvasPixels.TryGetValue(t, out pixels))
                pixels[y * t.width + x] = color;
        }

        public static void Release()
        {
            ReleaseSprite(ref teddyBearSprite);
            ReleaseSprite(ref bookSprite);
            ReleaseSprite(ref scarfSprite);
            ReleaseSprite(ref toyCarSprite);
            ReleaseSprite(ref mugSprite);
            ReleaseSprite(ref dollSprite);
            ReleaseSprite(ref sweetsSprite);
            ReleaseSprite(ref giftBoxSprite);
            ReleaseSprite(ref trainSprite);
            ReleaseSprite(ref snowGlobeSprite);
        }

        private static void ReleaseSprite(ref Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D texture = sprite.texture;
            UnityEngine.Object.Destroy(sprite);
            if (texture != null) UnityEngine.Object.Destroy(texture);
            sprite = null;
        }
    }
}