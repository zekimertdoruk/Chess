
using System.Collections.Generic;

namespace Chess;

public enum PieceType:byte
{
    Pawn,
    King,
    Knight,
    Bishop,
    Rook,
    Queen
}

public enum PieceColor : byte
{
    White,
    Black
}

public static class ColorExtension{

    public static PieceColor Opposite(this PieceColor color) => color == PieceColor.White ? PieceColor.Black : PieceColor.White;

    public static int ForwardSquare(this PieceColor color) => color == PieceColor.White ? 8 : -8;

    public static int BackwardSquare(this PieceColor color) => color == PieceColor.White ? -8 : 8;

    public static int HomeRank(this PieceColor color) => color == PieceColor.White ? 0 : 7;

    public static string Stringify(this PieceColor color)
    {
        return color == PieceColor.White ? "White" : "Black";
    }
}

public readonly record struct Piece(PieceType pieceType, PieceColor color){


    public readonly PieceType pieceType = pieceType;

    public readonly PieceColor color = color;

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