
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace chess;

public enum PieceType:byte
{
    Pawn,
    King,
    Knight,
    Bishop,
    Rook,
    Queen
}

public enum Color : byte
{
    White,
    Black
}

public static class ColorExtension{

    public static Color Opposite(this Color color)
    {
        return color == Color.White ? Color.Black : Color.White;
    }

    public static string Stringify(this Color color)
    {
        return color == Color.White ? "White" : "Black";
    }
}

public readonly record struct Piece(PieceType pieceType, Color color){


    public readonly PieceType pieceType = pieceType;

    public readonly Color color = color;

    public static readonly Dictionary<PieceType,char> PiecetoChar = new()
    {
        [PieceType.Pawn] = 'P',
        [PieceType.King] = 'K',
        [PieceType.Knight] = 'N',
        [PieceType.Bishop] = 'B',
        [PieceType.Rook] = 'R',
        [PieceType.Queen] = 'Q',
    };
    public static readonly Dictionary<char,PieceType> ChartoPiece = new()
    {
        ['P'] = PieceType.Pawn,
        ['K'] = PieceType.King,
        ['N'] = PieceType.Knight,
        ['B'] = PieceType.Bishop,
        ['R'] = PieceType.Rook,
        ['Q'] = PieceType.Queen,
    };
}