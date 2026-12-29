using UnityEngine;

// Rows are read from top to bottom. Positions use a top-left origin.
public sealed class RelicLevel
{
    public readonly string Name, Hint;
    public readonly string[] Rows;
    public readonly Vector2Int[][] Routes;
    public readonly int GuardDelay;

    public RelicLevel(string name, string hint, string[] rows, int guardDelay, params Vector2Int[][] routes)
    {
        Name = name;
        Hint = hint;
        Rows = rows;
        Routes = routes;
        GuardDelay = guardDelay;
    }
}

public static class RelicLevels
{
    // S entrance, C chest, A seal, D gate, P echo dust, B optional medallion.
    // Each route is traversed back and forth without duplicating either endpoint.
    public static readonly RelicLevel[] All =
    {
        new RelicLevel(
            "静谧回廊", "踩亮石板，趁守卫转身穿过",
            new[]
            {
                "############",
                "#S...#....C#",
                "#.##.#.#.#.#",
                "#.P..#.....#",
                "##.#.###.#.#",
                "#..#.#...#.#",
                "#.##.D.###.#",
                "#..#.#.###.#",
                "##.#.#...#.#",
                "#A.#.#.#...#",
                "#....#...#B#",
                "############"
            },
            3,
            new[]
            {
                new Vector2Int(7, 3), new Vector2Int(8, 3), new Vector2Int(9, 3)
            }),

        new RelicLevel(
            "回声石庭", "等守卫转弯，或走南侧外廊",
            new[]
            {
                "##############",
                "#...A.#.....C#",
                "#.###.#.###.##",
                "#...#.#.#....#",
                "###.#.#....#.#",
                "#...#.####.#.#",
                "#.#...###..#.#",
                "#.###.D....#.#",
                "#.P.###.####.#",
                "###.###...#..#",
                "#.....###.#.##",
                "#.###.#.....##",
                "#S....#B######",
                "##############"
            },
            2,
            new[]
            {
                new Vector2Int(9, 7), new Vector2Int(10, 7), new Vector2Int(10, 6),
                new Vector2Int(10, 5), new Vector2Int(10, 4), new Vector2Int(9, 4),
                new Vector2Int(8, 4), new Vector2Int(7, 4)
            }),

        new RelicLevel(
            "双印密室", "点亮两枚石印，再穿过北门",
            new[]
            {
                "################",
                "#B...#....#...C#",
                "####.#.##.#.##.#",
                "#....#..#...##.#",
                "#.##.........#.#",
                "#....##...##...#",
                "########D#######",
                "#..A.#....##..A#",
                "#.##.#.##.##.#.#",
                "#.#..P.#.....#.#",
                "#...#.......##.#",
                "#.#.###.###....#",
                "#.#.....#...##.#",
                "#..##.#.#.##...#",
                "#S....#...##..##",
                "################"
            },
            2,
            new[]
            {
                new Vector2Int(11, 12), new Vector2Int(11, 11), new Vector2Int(11, 10),
                new Vector2Int(10, 10), new Vector2Int(9, 10), new Vector2Int(8, 10),
                new Vector2Int(7, 10), new Vector2Int(6, 10), new Vector2Int(5, 10)
            },
            new[]
            {
                new Vector2Int(4, 3), new Vector2Int(4, 4), new Vector2Int(5, 4),
                new Vector2Int(6, 4), new Vector2Int(7, 4), new Vector2Int(8, 4),
                new Vector2Int(9, 4), new Vector2Int(10, 4), new Vector2Int(11, 4),
                new Vector2Int(12, 4)
            }),

        // T switches day/night. U and M are sun and moon gates. O links the two portals.
        new RelicLevel(
            "日月回廊", "切月进传送门，踩亮石板再切回日",
            new[]
            {
                "##################",
                "#O..#...#....#..C#",
                "###.#.#.#.##.#.#.#",
                "#...#.#.#..#...#.#",
                "#.......##.###.#.#",
                "#.#.###.#.M......#",
                "#...#...#B##.#T#.#",
                "###M########D#####",
                "#...#...#..#.....#",
                "#.#.#.#.#.##.#.#.#",
                "#...#.T.#A.#...#.#",
                "#.#...#.##M#####U#",
                "#####U###......T.#",
                "#...#...#.##.###.#",
                "#.#.#.#.#....#...#",
                "#.#..P..#.##.#.#.#",
                "#S..#.#.#O...#...#",
                "##################"
            },
            2,
            new[]
            {
                new Vector2Int(7, 3), new Vector2Int(7, 4), new Vector2Int(6, 4),
                new Vector2Int(5, 4), new Vector2Int(4, 4), new Vector2Int(3, 4),
                new Vector2Int(2, 4), new Vector2Int(1, 4), new Vector2Int(1, 3)
            },
            new[]
            {
                new Vector2Int(16, 2), new Vector2Int(16, 3), new Vector2Int(16, 4),
                new Vector2Int(16, 5), new Vector2Int(15, 5), new Vector2Int(14, 5),
                new Vector2Int(13, 5), new Vector2Int(12, 5), new Vector2Int(11, 5)
            }),

        // Push K onto W. Each ^ is safe for three turns, then dangerous for two.
        new RelicLevel(
            "沉眠圣殿", "石块先右推两格，再从下方向上推",
            new[]
            {
                "####################",
                "#B...#....#....#..C#",
                "###.##.#.###.#.#.#.#",
                "#...##T.#.^........#",
                "###M##.#.#.###.#.#.#",
                "##.........#...#...#",
                "##########D#########",
                "#A......U..#...#...#",
                "#.##.#.#####.#.#.#.#",
                "#..#..T###.........#",
                "#....#.^M..###.#.#.#",
                "##############M#####",
                "#...#####.T..#...#.#",
                "#.#.##W##.##...#...#",
                "#.#.##.##..........#",
                "#...K..####.####.#.#",
                "#.#.#..##.#^....#..#",
                "#..P#...U.....#....#",
                "#S..#...#..##...#.##",
                "####################"
            },
            2,
            new[]
            {
                new Vector2Int(18, 14), new Vector2Int(17, 14), new Vector2Int(16, 14),
                new Vector2Int(15, 14), new Vector2Int(14, 14), new Vector2Int(13, 14),
                new Vector2Int(12, 14), new Vector2Int(11, 14), new Vector2Int(10, 14),
                new Vector2Int(9, 14)
            },
            new[]
            {
                new Vector2Int(18, 7), new Vector2Int(18, 8), new Vector2Int(18, 9),
                new Vector2Int(17, 9), new Vector2Int(16, 9), new Vector2Int(15, 9),
                new Vector2Int(14, 9), new Vector2Int(13, 9), new Vector2Int(12, 9),
                new Vector2Int(11, 9), new Vector2Int(10, 9)
            },
            new[]
            {
                new Vector2Int(11, 1), new Vector2Int(12, 1), new Vector2Int(12, 2),
                new Vector2Int(12, 3), new Vector2Int(13, 3), new Vector2Int(14, 3),
                new Vector2Int(15, 3), new Vector2Int(16, 3), new Vector2Int(17, 3),
                new Vector2Int(18, 3)
            })
    };
}