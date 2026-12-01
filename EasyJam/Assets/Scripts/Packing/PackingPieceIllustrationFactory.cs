using UnityEngine;

namespace TheLastGift.Packing
{
    /// <summary>
    /// Shape-aware hand-drawn art for puzzle pieces whose object has to fit a
    /// non-square footprint. Each sprite is one continuous image; GiftPieceView
    /// slices it across the existing cells so empty footprint cells stay empty.
    /// </summary>
    internal static class PackingPieceIllustrationFactory
    {
        private const int CellPixels = 192;

        private static Sprite trainBar;
        private static Sprite toySoldier;
        private static Sprite snowGlobeBar;
        private static Sprite stocking;
        private static Sprite bell;
        private static Sprite ornament;
        private static Sprite ribbon;
        private static Sprite demoBurgundyT;
        private static Sprite demoGoldenT;
        private static Sprite demoZigzagS;

        public static Sprite CreateFor(GiftDefinition definition)
        {
            if (definition == null) return null;

            string key = ((definition.name ?? string.Empty) + " " +
                (definition.GiftName ?? string.Empty)).Trim().ToLowerInvariant();

            if (key.Contains("бордовая т"))
                return demoBurgundyT != null ? demoBurgundyT : (demoBurgundyT = CreateDemoBurgundyT());
            if (key.Contains("золотая т"))
                return demoGoldenT != null ? demoGoldenT : (demoGoldenT = CreateDemoGoldenT());
            if (key.Contains("хвойная г"))
                return stocking != null ? stocking : (stocking = CreateStocking());
            if (key.Contains("ореховая s"))
                return demoZigzagS != null ? demoZigzagS : (demoZigzagS = CreateDemoZigzagS());

            if (key.Contains("тяжёлый поезд") || key.Contains("heavybar"))
            {
                // Prefer an authored 4:1 train render when one is assigned by the art PR.
                if (definition.Sprite != null &&
                    definition.Sprite.rect.width / Mathf.Max(1f, definition.Sprite.rect.height) >= 3f)
                    return null;
                return trainBar != null ? trainBar : (trainBar = CreateTrainBar());
            }
            if (key.Contains("игрушка") || key.Contains("toysquare"))
                return toySoldier != null ? toySoldier : (toySoldier = CreateToySoldier());
            if (key.Contains("хрупкий шар") || key.Contains("fragilebar"))
                return snowGlobeBar != null ? snowGlobeBar : (snowGlobeBar = CreateSnowGlobeBar());
            if (key.Contains("левая часть") || key.Contains("leftl"))
                return stocking != null ? stocking : (stocking = CreateStocking());
            if (key.Contains("правая часть") || key.Contains("rightl"))
                return bell != null ? bell : (bell = CreateBell());
            if (key.Contains("маленький аксессуар") || key.Contains("accessorysquare"))
                return ornament != null ? ornament : (ornament = CreateOrnament());
            if (key.Contains("праздничная лента") || key.Contains("ribbonbar"))
                return ribbon != null ? ribbon : (ribbon = CreateRibbon());

            return null;
        }

        // Demo puzzle pieces used by SampleScene. These names must be handled as well
        // as the campaign GiftDefinition assets, otherwise the original tinted cells remain.
        private static Sprite CreateDemoBurgundyT()
        {
            var c = new Canvas("Packing_DemoBurgundyGift_T", 3, 2,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(2, 0), new Vector2Int(1, 1) });
            c.Gradient(new Color32(192, 211, 187, 255), new Color32(238, 228, 198, 255));
            c.SnowDots(41, 18, 5);

            c.RoundRect(20, 20, 556, 171, 25, new Color32(74, 40, 35, 255));
            c.RoundRect(29, 29, 547, 162, 19, new Color32(164, 43, 49, 255));
            c.Line(40, 57, 536, 57, 5, new Color32(238, 179, 82, 255));
            c.Rect(277, 30, 299, 161, new Color32(244, 190, 91, 255));
            c.Rect(29, 93, 547, 105, new Color32(242, 194, 104, 255));

            c.RoundRect(245, 188, 331, 306, 18, new Color32(75, 41, 35, 255));
            c.RoundRect(254, 197, 322, 298, 13, new Color32(181, 48, 53, 255));
            c.Line(288, 205, 288, 294, 7, new Color32(249, 209, 126, 255));
            c.Ellipse(217, 291, 288, 365, new Color32(76, 40, 35, 255));
            c.Ellipse(224, 299, 284, 357, new Color32(193, 52, 54, 255));
            c.Ellipse(288, 291, 359, 365, new Color32(76, 40, 35, 255));
            c.Ellipse(292, 299, 352, 357, new Color32(193, 52, 54, 255));
            c.Circle(288, 326, 19, new Color32(247, 198, 100, 255));
            c.Star(288, 326, 12, 5, new Color32(255, 228, 151, 255),
                new Color32(116, 69, 39, 255));
            c.Snowflake(90, 117, 20, new Color32(255, 235, 194, 255));
            c.Snowflake(490, 117, 20, new Color32(255, 235, 194, 255));
            c.ShapeOutline(new Color32(76, 43, 34, 255), 6);
            return c.Finish("Новогодний подарок с бантом — T");
        }

        private static Sprite CreateDemoGoldenT()
        {
            var c = new Canvas("Packing_DemoGoldenGarland_T", 3, 2,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(2, 0), new Vector2Int(1, 1) });
            c.Gradient(new Color32(166, 196, 157, 255), new Color32(235, 230, 197, 255));
            c.SnowDots(53, 18, 5);

            c.Line(40, 113, 536, 113, 38, new Color32(75, 42, 35, 255));
            c.Line(42, 116, 534, 116, 27, new Color32(39, 105, 68, 255));
            c.Line(44, 124, 532, 124, 4, new Color32(115, 159, 91, 255));
            for (int x = 96; x <= 480; x += 192)
            {
                c.Line(x, 111, x, 71, 7, new Color32(77, 43, 35, 255));
                c.Circle(x, 62, 48, new Color32(76, 42, 35, 255));
                c.Circle(x, 62, 40, x == 288
                    ? new Color32(224, 163, 59, 255)
                    : new Color32(177, 47, 50, 255));
                c.ArcHighlight(x - 8, 69, 19, 22);
                c.Circle(x, 108, 8, new Color32(246, 199, 105, 255));
            }

            c.Line(288, 157, 288, 291, 16, new Color32(76, 43, 34, 255));
            c.Line(288, 157, 288, 291, 9, new Color32(219, 168, 75, 255));
            c.Star(288, 326, 60, 28, new Color32(249, 205, 111, 255),
                new Color32(84, 48, 34, 255));
            c.Star(288, 326, 33, 15, new Color32(255, 232, 162, 255),
                new Color32(153, 99, 48, 255));
            c.Snowflake(67, 173, 19, new Color32(255, 246, 221, 255));
            c.Snowflake(510, 173, 19, new Color32(255, 246, 221, 255));
            c.ShapeOutline(new Color32(76, 43, 34, 255), 6);
            return c.Finish("Золотая новогодняя гирлянда — T");
        }

        private static Sprite CreateDemoZigzagS()
        {
            var c = new Canvas("Packing_DemoPeppermintRibbon_S", 3, 2,
                new[] { new Vector2Int(1, 0), new Vector2Int(2, 0),
                    new Vector2Int(0, 1), new Vector2Int(1, 1) });
            c.Gradient(new Color32(188, 211, 177, 255), new Color32(238, 230, 199, 255));
            c.SnowDots(67, 16, 5);

            c.Line(96, 286, 288, 286, 66, new Color32(76, 42, 35, 255));
            c.Line(96, 286, 288, 286, 52, new Color32(174, 42, 48, 255));
            c.Line(288, 286, 288, 98, 66, new Color32(76, 42, 35, 255));
            c.Line(288, 286, 288, 98, 52, new Color32(174, 42, 48, 255));
            c.Line(288, 98, 480, 98, 66, new Color32(76, 42, 35, 255));
            c.Line(288, 98, 480, 98, 52, new Color32(174, 42, 48, 255));

            c.Line(100, 310, 270, 310, 5, new Color32(246, 202, 112, 255));
            c.Line(312, 271, 312, 117, 5, new Color32(246, 202, 112, 255));
            c.Line(308, 74, 476, 74, 5, new Color32(246, 202, 112, 255));
            for (int x = 154; x <= 250; x += 48)
                c.Line(x, 262, x + 16, 310, 8, new Color32(255, 230, 188, 255));
            for (int y = 151; y <= 247; y += 48)
                c.Line(262, y, 314, y + 16, 8, new Color32(255, 230, 188, 255));
            for (int x = 346; x <= 442; x += 48)
                c.Line(x, 74, x + 16, 122, 8, new Color32(255, 230, 188, 255));

            c.Circle(288, 286, 15, new Color32(244, 189, 91, 255));
            c.Circle(288, 98, 15, new Color32(244, 189, 91, 255));
            c.Snowflake(105, 350, 16, new Color32(255, 247, 224, 255));
            c.Holly(482, 44, 0.55f);
            c.ShapeOutline(new Color32(76, 43, 34, 255), 6);
            return c.Finish("Мятная конфетная лента — S");
        }

        private static Sprite CreateTrainBar()
        {
            var c = new Canvas("Packing_ChristmasToyTrainBar", 4, 1,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(2, 0), new Vector2Int(3, 0) });
            c.Gradient(new Color32(205, 222, 201, 255), new Color32(241, 230, 196, 255));
            c.SnowDots(17, 18, 5);

            // Continuous wooden track and a connected locomotive with a gift carriage.
            c.RoundRect(20, 20, 748, 49, 13, new Color32(76, 43, 35, 255));
            c.RoundRect(28, 27, 740, 43, 8, new Color32(139, 87, 49, 255));
            c.Line(39, 34, 729, 34, 3, new Color32(239, 190, 101, 255));

            // Locomotive boiler and front lamp.
            c.RoundRect(48, 65, 331, 131, 20, new Color32(71, 39, 34, 255));
            c.RoundRect(56, 73, 323, 124, 17, new Color32(176, 43, 45, 255));
            c.Circle(104, 102, 46, new Color32(75, 40, 35, 255));
            c.Circle(104, 102, 38, new Color32(204, 62, 53, 255));
            c.Circle(104, 102, 15, new Color32(244, 185, 82, 255));
            c.Circle(104, 102, 8, new Color32(255, 224, 145, 255));
            c.RoundRect(174, 100, 300, 168, 12, new Color32(72, 40, 34, 255));
            c.RoundRect(182, 108, 292, 161, 9, new Color32(38, 83, 105, 255));
            c.Line(237, 111, 237, 158, 4, new Color32(239, 185, 84, 255));
            c.Line(185, 111, 290, 111, 3, new Color32(243, 196, 106, 255));
            c.RoundRect(78, 143, 125, 174, 8, new Color32(71, 39, 34, 255));
            c.RoundRect(87, 150, 116, 179, 7, new Color32(41, 42, 43, 255));
            c.Circle(102, 182, 6, new Color32(247, 194, 92, 255));

            // Gift carriage with a green body and a small wrapped parcel.
            c.RoundRect(352, 72, 705, 137, 15, new Color32(72, 40, 34, 255));
            c.RoundRect(360, 80, 697, 130, 12, new Color32(42, 106, 73, 255));
            c.Line(365, 92, 692, 92, 3, new Color32(89, 151, 96, 255));
            for (int x = 390; x <= 660; x += 54)
                c.Line(x, 83, x, 127, 3, new Color32(223, 172, 78, 255));
            c.RoundRect(474, 100, 578, 151, 9, new Color32(82, 43, 35, 255));
            c.RoundRect(481, 107, 571, 145, 7, new Color32(190, 49, 50, 255));
            c.Rect(520, 107, 532, 145, new Color32(245, 193, 87, 255));
            c.Rect(481, 122, 571, 132, new Color32(245, 193, 87, 255));
            c.Ellipse(494, 143, 532, 169, new Color32(192, 48, 51, 255));
            c.Ellipse(524, 143, 562, 169, new Color32(192, 48, 51, 255));
            c.Circle(528, 151, 8, new Color32(248, 203, 112, 255));

            // Wheels and connecting rods unify the illustration from end to end.
            for (int x = 105; x <= 670; x += 112)
            {
                c.Circle(x, 59, 24, new Color32(59, 39, 34, 255));
                c.Circle(x, 59, 17, new Color32(179, 119, 58, 255));
                c.Circle(x, 59, 8, new Color32(246, 206, 121, 255));
            }
            c.Line(104, 59, 216, 59, 5, new Color32(225, 179, 93, 255));
            c.Line(216, 59, 328, 59, 5, new Color32(225, 179, 93, 255));
            c.Line(438, 59, 550, 59, 5, new Color32(225, 179, 93, 255));
            c.Snowflake(386, 160, 12, new Color32(255, 248, 225, 255));
            c.Snowflake(640, 160, 12, new Color32(255, 248, 225, 255));
            c.ShapeOutline(new Color32(76, 43, 34, 255), 5);
            return c.Finish("Игрушечный новогодний поезд");
        }

        private static Sprite CreateSnowGlobeBar()
        {
            var c = new Canvas("Packing_SnowGlobeBar", 4, 1,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0) });
            c.Gradient(new Color32(163, 201, 192, 255), new Color32(226, 240, 230, 255));
            c.SnowDots(34, 14, 5);

            // A long wooden display rail makes the four-cell silhouette read as one object.
            c.RoundRect(20, 22, 748, 77, 20, new Color32(78, 45, 34, 255));
            c.RoundRect(27, 29, 741, 70, 16, new Color32(135, 83, 49, 255));
            c.RoundRect(44, 47, 724, 60, 6, new Color32(211, 157, 86, 255));
            c.Line(45, 34, 723, 34, 3, new Color32(246, 204, 119, 255));

            const int cx = 384;
            const int cy = 115;
            c.Circle(cx, cy, 78, new Color32(73, 48, 40, 255));
            c.Circle(cx, cy, 70, new Color32(100, 157, 166, 255));
            c.Circle(cx, cy, 63, new Color32(199, 229, 227, 255));
            c.Ellipse(cx - 56, cy + 30, cx + 56, cy + 66, new Color32(249, 247, 220, 255));

            // Tiny warm cottage and fir tree inside the glass.
            c.RoundRect(cx - 47, cy - 1, cx - 2, cy + 42, 4, new Color32(229, 199, 153, 255));
            c.Polygon(new[]
            {
                new Vector2Int(cx - 54, cy + 4), new Vector2Int(cx - 25, cy + 32),
                new Vector2Int(cx + 3, cy + 4)
            }, new Color32(157, 58, 49, 255), new Color32(77, 44, 35, 255), 3);
            c.Rect(cx - 29, cy + 11, cx - 17, cy + 33, new Color32(255, 219, 127, 255));
            c.Polygon(new[]
            {
                new Vector2Int(cx + 22, cy + 4), new Vector2Int(cx + 9, cy + 29),
                new Vector2Int(cx + 20, cy + 25), new Vector2Int(cx + 9, cy + 48),
                new Vector2Int(cx + 55, cy + 15), new Vector2Int(cx + 40, cy + 17)
            }, new Color32(40, 111, 72, 255), new Color32(61, 49, 38, 255), 3);
            c.Rect(cx + 27, cy - 1, cx + 37, cy + 12, new Color32(109, 70, 43, 255));
            c.Circle(cx - 39, cy + 48, 4, Color.white);
            c.Circle(cx + 48, cy + 43, 5, Color.white);
            c.ArcHighlight(cx - 16, cy + 18, 40, 42);

            // Evergreen sprigs and small baubles balance the long horizontal silhouette.
            for (int side = -1; side <= 1; side += 2)
            {
                int bx = cx + side * 264;
                c.Line(bx - side * 52, 82, bx + side * 52, 159, 4, new Color32(91, 75, 49, 255));
                for (int i = 0; i < 3; i++)
                {
                    int yy = 91 + i * 24;
                    int xx = bx + side * (28 - i * 8);
                    c.Ellipse(xx - 34, yy - 8, xx + 7, yy + 11, new Color32(42, 112, 74, 255));
                    c.Ellipse(xx - 6, yy - 8, xx + 35, yy + 11, new Color32(57, 137, 83, 255));
                }
                c.Snowflake(bx + side * 101, 108, 15, new Color32(255, 250, 228, 255));
                c.Circle(bx + side * 96, 46, 7, new Color32(185, 52, 49, 255));
            }
            c.ShapeOutline(new Color32(76, 43, 34, 255), 5);
            return c.Finish("Праздничный снежный шар");
        }

        private static Sprite CreateToySoldier()
        {
            var c = new Canvas("Packing_ChristmasNutcracker", 2, 2,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(0, 1), new Vector2Int(1, 1) });
            c.Gradient(new Color32(208, 222, 191, 255), new Color32(242, 228, 191, 255));
            c.SnowDots(29, 12, 4);

            // A small painted wooden nutcracker, with a tall hat and red uniform.
            c.RoundRect(83, 57, 301, 268, 36, new Color32(77, 42, 35, 255));
            c.RoundRect(94, 69, 290, 257, 29, new Color32(170, 43, 48, 255));
            c.RoundRect(105, 82, 278, 247, 20, new Color32(197, 57, 55, 255));
            c.Line(110, 105, 274, 105, 8, new Color32(244, 190, 87, 255));
            c.Line(112, 235, 272, 235, 7, new Color32(244, 190, 87, 255));
            c.Rect(180, 80, 194, 248, new Color32(242, 189, 87, 255));

            // Head and hair.
            c.Ellipse(117, 174, 267, 328, new Color32(74, 42, 35, 255));
            c.Ellipse(127, 184, 257, 319, new Color32(247, 205, 151, 255));
            c.RoundRect(115, 238, 270, 274, 14, new Color32(76, 42, 36, 255));
            c.RoundRect(123, 244, 262, 267, 10, new Color32(245, 234, 211, 255));
            c.Ellipse(134, 186, 249, 224, new Color32(94, 48, 37, 255));
            c.Ellipse(118, 212, 146, 270, new Color32(94, 48, 37, 255));
            c.Ellipse(238, 212, 266, 270, new Color32(94, 48, 37, 255));

            // Tall black hat with a red band and a golden star.
            c.RoundRect(119, 289, 265, 348, 14, new Color32(69, 40, 35, 255));
            c.RoundRect(132, 293, 252, 355, 11, new Color32(35, 48, 47, 255));
            c.RoundRect(108, 286, 276, 306, 9, new Color32(72, 40, 35, 255));
            c.RoundRect(116, 292, 268, 301, 5, new Color32(179, 42, 48, 255));
            c.Star(192, 330, 16, 7, new Color32(246, 195, 91, 255),
                new Color32(93, 58, 37, 255));

            // Friendly face, white moustache and two gold buttons.
            c.Circle(158, 246, 5, new Color32(48, 39, 34, 255));
            c.Circle(226, 246, 5, new Color32(48, 39, 34, 255));
            c.Ellipse(149, 198, 235, 238, new Color32(248, 237, 213, 255));
            c.Ellipse(160, 214, 193, 233, new Color32(247, 239, 220, 255));
            c.Ellipse(190, 214, 223, 233, new Color32(247, 239, 220, 255));
            c.Circle(192, 208, 5, new Color32(79, 43, 36, 255));
            c.Line(172, 190, 212, 190, 3, new Color32(153, 76, 53, 255));
            c.Circle(192, 164, 10, new Color32(248, 196, 88, 255));
            c.Circle(192, 124, 10, new Color32(248, 196, 88, 255));
            c.Holly(243, 148, 0.55f);
            c.ShapeOutline(new Color32(76, 43, 34, 255), 5);
            return c.Finish("Деревянный щелкунчик");
        }

        private static Sprite CreateStocking()
        {
            var c = new Canvas("Packing_Stocking_L", 2, 3,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(0, 1), new Vector2Int(0, 2) });
            c.Gradient(new Color32(105, 38, 43, 255), new Color32(173, 65, 61, 255));
            c.SnowDots(22, 16, 5);

            // Knitted shaft and the toe that turns right across the bottom row.
            c.RoundRect(48, 128, 205, 553, 34, new Color32(77, 35, 35, 255));
            c.RoundRect(56, 136, 197, 548, 30, new Color32(174, 44, 52, 255));
            c.RoundRect(112, 112, 366, 242, 48, new Color32(77, 35, 35, 255));
            c.RoundRect(120, 120, 358, 234, 42, new Color32(184, 49, 54, 255));
            c.Ellipse(300, 131, 361, 220, new Color32(210, 70, 66, 255));

            // Cream knitted cuff.
            c.RoundRect(45, 490, 208, 558, 17, new Color32(78, 43, 34, 255));
            c.RoundRect(51, 496, 202, 552, 14, new Color32(250, 229, 191, 255));
            c.Line(61, 510, 192, 510, 3, new Color32(221, 194, 148, 255));
            c.Line(61, 527, 192, 527, 3, new Color32(221, 194, 148, 255));
            c.Line(61, 543, 192, 543, 3, new Color32(221, 194, 148, 255));

            // Small woven bands, heel and toe patches.
            for (int y = 260; y <= 430; y += 52)
                c.Line(75, y, 179, y, 4, new Color32(225, 101, 82, 255));
            c.RoundRect(80, 126, 159, 214, 21, new Color32(145, 41, 46, 255));
            c.RoundRect(294, 137, 362, 212, 18, new Color32(245, 222, 183, 255));
            c.Snowflake(128, 336, 27, new Color32(255, 226, 164, 255));
            c.Holly(142, 454, 0.65f);
            c.Line(72, 228, 72, 462, 4, new Color32(237, 128, 105, 255));
            c.ShapeOutline(new Color32(76, 39, 37, 255), 5);
            return c.Finish("Рождественский чулок");
        }

        private static Sprite CreateBell()
        {
            var c = new Canvas("Packing_Bell_L_Mirrored", 2, 3,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(1, 1), new Vector2Int(1, 2) });
            c.Gradient(new Color32(128, 155, 119, 255), new Color32(224, 221, 173, 255));
            c.SnowDots(18, 15, 5);

            // The loop and ribbon rise in the right column; the bell widens left along its base.
            c.RoundRect(286, 86, 363, 527, 35, new Color32(77, 45, 34, 255));
            c.RoundRect(296, 96, 353, 519, 27, new Color32(47, 111, 74, 255));
            c.RoundRect(307, 452, 346, 540, 18, new Color32(224, 175, 83, 255));
            c.RoundRect(275, 488, 369, 574, 34, new Color32(76, 43, 34, 255));
            c.RoundRect(283, 496, 361, 566, 28, new Color32(43, 103, 70, 255));

            c.Polygon(new[]
            {
                new Vector2Int(151, 270), new Vector2Int(306, 270),
                new Vector2Int(353, 219), new Vector2Int(363, 116),
                new Vector2Int(339, 68), new Vector2Int(85, 68),
                new Vector2Int(56, 121), new Vector2Int(77, 219)
            }, new Color32(222, 163, 59, 255), new Color32(76, 43, 34, 255), 8);
            c.Polygon(new[]
            {
                new Vector2Int(105, 177), new Vector2Int(159, 254),
                new Vector2Int(306, 254), new Vector2Int(330, 177)
            }, new Color32(250, 207, 101, 255), new Color32(235, 183, 88, 255), 3);
            c.Line(88, 132, 344, 132, 5, new Color32(255, 224, 143, 255));
            c.RoundRect(58, 68, 362, 100, 13, new Color32(156, 105, 46, 255));
            c.Line(78, 81, 343, 81, 4, new Color32(255, 216, 119, 255));
            c.Circle(214, 62, 23, new Color32(121, 70, 42, 255));
            c.Circle(214, 62, 14, new Color32(235, 177, 77, 255));

            // A red bow at the top and a simple engraved snowflake on the bell.
            c.Ellipse(267, 395, 337, 458, new Color32(173, 45, 49, 255));
            c.Ellipse(326, 395, 396, 458, new Color32(193, 53, 53, 255));
            c.Circle(332, 426, 18, new Color32(245, 190, 91, 255));
            c.Snowflake(211, 180, 27, new Color32(255, 238, 191, 255));
            c.Holly(332, 319, 0.5f);
            c.ShapeOutline(new Color32(76, 43, 34, 255), 5);
            return c.Finish("Золотой рождественский колокольчик");
        }

        private static Sprite CreateOrnament()
        {
            var c = new Canvas("Packing_ChristmasOrnament", 2, 2,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(0, 1), new Vector2Int(1, 1) });
            c.Gradient(new Color32(204, 216, 187, 255), new Color32(241, 231, 194, 255));
            c.SnowDots(24, 10, 4);

            c.Circle(192, 191, 141, new Color32(75, 42, 37, 255));
            c.Circle(192, 191, 132, new Color32(167, 44, 50, 255));
            c.Circle(192, 191, 119, new Color32(203, 62, 61, 255));
            c.ArcHighlight(158, 239, 72, 74);
            c.Arc(192, 191, 106, 166, 328, new Color32(247, 196, 94, 255), 10);
            c.RoundRect(161, 319, 223, 371, 10, new Color32(228, 177, 76, 255));
            c.Line(191, 370, 225, 397, 5, new Color32(127, 83, 45, 255));
            c.Snowflake(192, 186, 49, new Color32(255, 229, 156, 255));
            c.Holly(290, 112, 0.72f);
            c.ShapeOutline(new Color32(77, 46, 35, 255), 5);
            return c.Finish("Новогодний ёлочный шар");
        }

        private static Sprite CreateRibbon()
        {
            var c = new Canvas("Packing_RedGoldRibbonBar", 4, 1,
                new[] { new Vector2Int(0, 0), new Vector2Int(1, 0),
                    new Vector2Int(2, 0), new Vector2Int(3, 0) });
            c.Gradient(new Color32(155, 184, 143, 255), new Color32(222, 230, 194, 255));
            c.SnowDots(30, 12, 5);

            c.RoundRect(18, 57, 750, 151, 34, new Color32(76, 42, 36, 255));
            c.RoundRect(25, 64, 743, 144, 30, new Color32(166, 39, 48, 255));
            c.RoundRect(43, 123, 725, 136, 6, new Color32(225, 88, 69, 255));
            c.Line(39, 72, 729, 72, 5, new Color32(245, 194, 103, 255));
            c.Line(39, 143, 729, 143, 5, new Color32(245, 194, 103, 255));

            for (int x = 100; x <= 650; x += 184)
                c.Holly(x, 103, 0.33f);

            c.Ellipse(329, 73, 421, 164, new Color32(75, 39, 35, 255));
            c.Ellipse(346, 86, 420, 151, new Color32(216, 68, 58, 255));
            c.Ellipse(380, 73, 472, 164, new Color32(75, 39, 35, 255));
            c.Ellipse(382, 86, 456, 151, new Color32(191, 48, 51, 255));
            c.Polygon(new[]
            {
                new Vector2Int(384, 96), new Vector2Int(324, 8),
                new Vector2Int(393, 26), new Vector2Int(415, 98)
            }, new Color32(173, 44, 49, 255), new Color32(76, 43, 34, 255), 4);
            c.Polygon(new[]
            {
                new Vector2Int(411, 96), new Vector2Int(468, 8),
                new Vector2Int(403, 26), new Vector2Int(383, 98)
            }, new Color32(188, 48, 51, 255), new Color32(76, 43, 34, 255), 4);
            c.Circle(399, 116, 31, new Color32(232, 177, 79, 255));
            c.Circle(399, 116, 20, new Color32(255, 219, 129, 255));
            c.Snowflake(210, 106, 14, new Color32(255, 236, 195, 255));
            c.Snowflake(590, 106, 14, new Color32(255, 236, 195, 255));
            c.ShapeOutline(new Color32(76, 43, 34, 255), 5);
            return c.Finish("Красная лента с золотым бантом");
        }

        private sealed class Canvas
        {
            private readonly int columns;
            private readonly int rows;
            private readonly int width;
            private readonly int height;
            private readonly bool[] occupied;
            private readonly Color32[] pixels;
            private readonly Texture2D texture;

            public Canvas(string name, int columns, int rows, Vector2Int[] cells)
            {
                this.columns = columns;
                this.rows = rows;
                width = columns * CellPixels;
                height = rows * CellPixels;
                occupied = new bool[columns * rows];
                for (int i = 0; i < cells.Length; i++)
                    if (cells[i].x >= 0 && cells[i].x < columns && cells[i].y >= 0 && cells[i].y < rows)
                        occupied[cells[i].y * columns + cells[i].x] = true;

                pixels = new Color32[width * height];
                texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.name = name;
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.hideFlags = HideFlags.HideAndDontSave;
            }

            private bool IsOccupied(int x, int y)
            {
                if (x < 0 || x >= width || y < 0 || y >= height) return false;
                return occupied[(y / CellPixels) * columns + x / CellPixels];
            }

            public void Pixel(int x, int y, Color32 color)
            {
                if (IsOccupied(x, y)) pixels[y * width + x] = color;
            }

            public void Gradient(Color32 bottom, Color32 top)
            {
                for (int y = 0; y < height; y++)
                {
                    float t = y / (float)Mathf.Max(1, height - 1);
                    var color = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(bottom.r, top.r, t)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(bottom.g, top.g, t)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(bottom.b, top.b, t)), 255);
                    for (int x = 0; x < width; x++) Pixel(x, y, color);
                }
            }

            public void SnowDots(int seed, int count, int maxRadius)
            {
                // Fixed positions keep the artwork stable and avoid random variation between pieces.
                uint state = unchecked((uint)(seed * 747796405 + 2891336453));
                for (int i = 0; i < count; i++)
                {
                    state = unchecked(state * 1664525u + 1013904223u);
                    int x = (int)(state % (uint)width);
                    state = unchecked(state * 1664525u + 1013904223u);
                    int y = (int)(state % (uint)height);
                    int r = 1 + (int)(state % (uint)Mathf.Max(2, maxRadius));
                    Circle(x, y, r, new Color32(255, 255, 239, 100));
                }
            }

            public void Rect(int x0, int y0, int x1, int y1, Color32 color)
            {
                for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                    Pixel(x, y, color);
            }

            public void RoundRect(int x0, int y0, int x1, int y1, int radius, Color32 color)
            {
                int minX = Mathf.Min(x0, x1), maxX = Mathf.Max(x0, x1);
                int minY = Mathf.Min(y0, y1), maxY = Mathf.Max(y0, y1);
                int r = Mathf.Max(0, radius);
                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    int nx = Mathf.Clamp(x, minX + r, maxX - r);
                    int ny = Mathf.Clamp(y, minY + r, maxY - r);
                    int dx = x - nx, dy = y - ny;
                    if (dx * dx + dy * dy <= r * r) Pixel(x, y, color);
                }
            }

            public void Circle(int cx, int cy, int radius, Color32 color)
            {
                int r2 = radius * radius;
                for (int y = cy - radius; y <= cy + radius; y++)
                for (int x = cx - radius; x <= cx + radius; x++)
                {
                    int dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= r2) Pixel(x, y, color);
                }
            }

            public void Ellipse(int x0, int y0, int x1, int y1, Color32 color)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
                float rx = Mathf.Max(1f, (x1 - x0) * 0.5f);
                float ry = Mathf.Max(1f, (y1 - y0) * 0.5f);
                for (int y = Mathf.Min(y0, y1); y <= Mathf.Max(y0, y1); y++)
                for (int x = Mathf.Min(x0, x1); x <= Mathf.Max(x0, x1); x++)
                {
                    float dx = (x - cx) / rx, dy = (y - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Pixel(x, y, color);
                }
            }

            public void Line(int x0, int y0, int x1, int y1, int thickness, Color32 color)
            {
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                int radius = Mathf.Max(1, thickness / 2);
                if (steps == 0) { Circle(x0, y0, radius, color); return; }
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Circle(Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)),
                        Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), radius, color);
                }
            }

            public void Polygon(Vector2Int[] points, Color32 fill, Color32 outline, int outlineWidth)
            {
                int minX = width, minY = height, maxX = 0, maxY = 0;
                for (int i = 0; i < points.Length; i++)
                {
                    minX = Mathf.Min(minX, points[i].x); maxX = Mathf.Max(maxX, points[i].x);
                    minY = Mathf.Min(minY, points[i].y); maxY = Mathf.Max(maxY, points[i].y);
                }

                for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                    {
                        Vector2Int a = points[i], b = points[j];
                        bool crosses = (a.y > y) != (b.y > y) &&
                            x < (b.x - a.x) * (y - a.y) / (float)(b.y - a.y) + a.x;
                        if (crosses) inside = !inside;
                    }
                    if (inside) Pixel(x, y, fill);
                }

                for (int i = 0; i < points.Length; i++)
                {
                    Vector2Int a = points[i], b = points[(i + 1) % points.Length];
                    Line(a.x, a.y, b.x, b.y, outlineWidth, outline);
                }
            }

            public void Star(int cx, int cy, int outerRadius, int innerRadius, Color32 fill, Color32 outline)
            {
                var points = new Vector2Int[10];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                    int radius = i % 2 == 0 ? outerRadius : innerRadius;
                    points[i] = new Vector2Int(
                        cx + Mathf.RoundToInt(Mathf.Cos(angle) * radius),
                        cy + Mathf.RoundToInt(Mathf.Sin(angle) * radius));
                }
                Polygon(points, fill, outline, 2);
            }

            public void Snowflake(int cx, int cy, int radius, Color32 color)
            {
                Line(cx - radius, cy, cx + radius, cy, 2, color);
                Line(cx, cy - radius, cx, cy + radius, 2, color);
                Line(cx - radius * 2 / 3, cy - radius * 2 / 3,
                    cx + radius * 2 / 3, cy + radius * 2 / 3, 2, color);
                Line(cx - radius * 2 / 3, cy + radius * 2 / 3,
                    cx + radius * 2 / 3, cy - radius * 2 / 3, 2, color);
                Circle(cx, cy, 3, new Color32(244, 190, 91, 255));
            }

            public void Holly(int x, int y, float scale)
            {
                int s = Mathf.Max(1, Mathf.RoundToInt(scale * 100f));
                Ellipse(x - 46 * s / 100, y - 16 * s / 100,
                    x + 8 * s / 100, y + 18 * s / 100, new Color32(39, 104, 68, 255));
                Ellipse(x - 6 * s / 100, y - 35 * s / 100,
                    x + 45 * s / 100, y + 2 * s / 100, new Color32(54, 132, 78, 255));
                Line(x - 34 * s / 100, y + 2 * s / 100,
                    x + 28 * s / 100, y - 16 * s / 100, 2, new Color32(224, 193, 119, 255));
                Circle(x + 8 * s / 100, y + 5 * s / 100, Mathf.Max(3, 10 * s / 100),
                    new Color32(180, 45, 49, 255));
                Circle(x + 25 * s / 100, y - 5 * s / 100, Mathf.Max(3, 8 * s / 100),
                    new Color32(180, 45, 49, 255));
            }

            public void ArcHighlight(int x, int y, int rx, int ry)
            {
                for (int i = 0; i <= 18; i++)
                {
                    float a = Mathf.Lerp(205f, 295f, i / 18f) * Mathf.Deg2Rad;
                    int px = x + Mathf.RoundToInt(Mathf.Cos(a) * rx);
                    int py = y + Mathf.RoundToInt(Mathf.Sin(a) * ry);
                    Circle(px, py, 3, new Color32(255, 255, 255, 210));
                }
            }

            public void Arc(int cx, int cy, int rx, int ry, int startDegrees, Color32 color, int thickness)
            {
                int previousX = 0, previousY = 0;
                for (int i = 0; i <= 60; i++)
                {
                    float angle = Mathf.Lerp(startDegrees, startDegrees + 180f, i / 60f) * Mathf.Deg2Rad;
                    int x = cx + Mathf.RoundToInt(Mathf.Cos(angle) * rx);
                    int y = cy + Mathf.RoundToInt(Mathf.Sin(angle) * ry);
                    if (i > 0) Line(previousX, previousY, x, y, thickness, color);
                    previousX = x; previousY = y;
                }
            }

            public void ShapeOutline(Color32 color, int thickness)
            {
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < columns; x++)
                {
                    if (!occupied[y * columns + x]) continue;
                    int x0 = x * CellPixels, y0 = y * CellPixels;
                    int x1 = x0 + CellPixels - 1, y1 = y0 + CellPixels - 1;
                    if (x == 0 || !occupied[y * columns + x - 1]) Line(x0, y0, x0, y1, thickness, color);
                    if (x == columns - 1 || !occupied[y * columns + x + 1]) Line(x1, y0, x1, y1, thickness, color);
                    if (y == 0 || !occupied[(y - 1) * columns + x]) Line(x0, y0, x1, y0, thickness, color);
                    if (y == rows - 1 || !occupied[(y + 1) * columns + x]) Line(x0, y1, x1, y1, thickness, color);
                }
            }

            public Sprite Finish(string spriteName)
            {
                texture.SetPixels32(pixels);
                texture.Apply(false, true);
                Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
                    new Vector2(0.5f, 0.5f), CellPixels, 0, SpriteMeshType.FullRect);
                sprite.name = spriteName;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }
        }

        public static void Release()
        {
            ReleaseSprite(ref trainBar);
            ReleaseSprite(ref toySoldier);
            ReleaseSprite(ref snowGlobeBar);
            ReleaseSprite(ref stocking);
            ReleaseSprite(ref bell);
            ReleaseSprite(ref ornament);
            ReleaseSprite(ref ribbon);
            ReleaseSprite(ref demoBurgundyT);
            ReleaseSprite(ref demoGoldenT);
            ReleaseSprite(ref demoZigzagS);
        }

        private static void ReleaseSprite(ref Sprite sprite)
        {
            if (sprite == null) return;
            Texture2D texture = sprite.texture;
            Object.Destroy(sprite);
            if (texture != null) Object.Destroy(texture);
            sprite = null;
        }
    }
}
