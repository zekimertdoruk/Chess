
using System;
using System.Collections.Generic;
using System.Text;

namespace Chess;

[Flags]
public enum CastlingAvailability:byte
{
    Neither = 0,
    Queenside = 1 << 0,
    Kingside = 1 << 1,
    Both = Queenside | Kingside,
}

public struct CastlingRights(CastlingRights castlingRights)
{
    private CastlingAvailability _white = castlingRights._white;
    private CastlingAvailability _black = castlingRights._black;

    public CastlingAvailability this[PieceColor color]
    {
        readonly get => color == PieceColor.White ? _white : _black;
        set
        {
            if (color == PieceColor.White) _white = value;
            else _black = value;
        }
    }
}

public enum MoveResult : byte
{
    None,
    WhiteVictory,
    BlackVictory,
    Draw,
}

public record struct MoveInfo(Move move,MoveResult moveResult,PieceType? takenPieceType,int prevEnpassantSquare,CastlingRights prevCastlingRights)
{
    public Move move = move;
    public MoveResult moveResult = moveResult;
    public PieceType? takenPieceType = takenPieceType;
    public int prevEnpassantSquare = prevEnpassantSquare;
    public CastlingRights prevCastlingRights = prevCastlingRights;
}

public class Board
{
    public Piece?[] Square;
    public PieceColor turnColor = PieceColor.White;
    public CastlingRights CastlingRights;
    public Dictionary<PieceColor,int> KingPositions;
    private int[][] _checkingPieces = null;
    private (int,int[])[] _pinnedPieces = null;
    public int[][] CheckingPieces {
        get {
            if(_checkingPieces is null){
                (_checkingPieces,_pinnedPieces) = Move.GetAttacksAndPins(this,KingPositions[turnColor],turnColor.Opposite());       
            }
            return _checkingPieces;
        }
    }    
    public (int PinnedPiece, int[] PinSquares)[] PinnedPieces {get {
            if(_pinnedPieces is null){
                (_checkingPieces,_pinnedPieces) = Move.GetAttacksAndPins(this,KingPositions[turnColor],turnColor.Opposite());       
            }
            return _pinnedPieces;
        }
    }
    public int EnPassantSquare;

    public static int PosToFile(int position) => position % 8;

    public static int PosToRank(int position) => position / 8;

    public static (int file,int rank) PosToFileRank(int position) => (position % 8,position / 8);

    public static int FileRankToPos(int file, int rank) => 8 * rank + file;

    public static bool ValidFileRank(int file,int rank) => 0 <= file && file < 8 && 0 <= rank && rank < 8;

    public bool SquareIsFree(int position) => Square[position] is null;

    public bool SquareHasColorPiece(int position,PieceColor color) => Square[position] is not null && Square[position]?.color == color;

    public bool SquareHasPiece(int position,Piece piece) => Square[position] == piece;

    public static string PosToString(int position) => $"{(char)(PosToFile(position) + 'a')}{PosToRank(position)+1}";

    public static int StringToPos(string str)
    {
        if(str.Length != 2){return -1;}
        int file = str[0] - 'a';
        int rank = str[1] - '1';
        if (ValidFileRank(file, rank))
        {
            return FileRankToPos(file,rank);
        }
        else{return -1;}
    }

    public MoveInfo MakeMove(Move move)
    {
        Piece piece = (Piece)Square[move.startPos];
        PieceType pieceType = piece.pieceType;
        PieceColor color = piece.color;
        PieceType? takenPieceType = Square[move.endPos]?.pieceType;
        int prevEnpassantSquare = EnPassantSquare;
        CastlingRights prevCastlingRights = new(CastlingRights);
        Square[move.endPos] = Square[move.startPos];
        Square[move.startPos] = null;
        switch (move.moveType)
        {
            case MoveType.KingsideCastle:
                Square[move.endPos+1] = null;
                Square[move.endPos-1] = new Piece(PieceType.Rook,color);
                CastlingRights[color] &= ~CastlingAvailability.Kingside;
                break;
            case MoveType.QueensideCastle:
                Square[move.endPos-2] = null;
                Square[move.endPos+1] = new Piece(PieceType.Rook,color);
                CastlingRights[color] &= ~CastlingAvailability.Queenside;
                break;
            case MoveType.InitialPawn:
                EnPassantSquare = move.endPos + color.BackwardSquare();
                break;
            case MoveType.EnPassant:
                Square[move.endPos + color.BackwardSquare()] = null;
                break;
            case MoveType.Promotion:
                Square[move.endPos] = new Piece(move.promotionPiece,color);
                break;
        }
        if(move.moveType != MoveType.InitialPawn)
        {
            EnPassantSquare = -1;
        }
        // Revoke castling rights if moved king
        if (pieceType == PieceType.King)
        {
            CastlingRights[color] &= ~CastlingAvailability.Kingside;
            CastlingRights[color] &= ~CastlingAvailability.Queenside;
            KingPositions[color] = move.endPos;
        }
        // Revoke castling rights if moved rook
        if (pieceType == PieceType.Rook)
        {
            var (file,rank) = PosToFileRank(move.startPos);
            if(file == 0 && rank == color.HomeRank())
            {
                CastlingRights[color] &= ~CastlingAvailability.Queenside;
            }
            if(file == 7 && rank == color.HomeRank())
            {
                CastlingRights[color] &= ~CastlingAvailability.Kingside;
            }
        }
        // Revoke opponent castling rights if taken rook
        var (endFile,endRank) = PosToFileRank(move.endPos);
        if (endFile == 0 && endRank == color.Opposite().HomeRank())
        {
            CastlingRights[color.Opposite()] &= ~CastlingAvailability.Queenside;
        }
        if (endFile == 7 && endRank == color.Opposite().HomeRank())
        {
            CastlingRights[color.Opposite()] &= ~CastlingAvailability.Kingside;
        }
        turnColor = turnColor.Opposite();
        // Get checks on the king and pinned pieces for the new board position
        (_checkingPieces,_pinnedPieces) = Move.GetAttacksAndPins(this,KingPositions[turnColor],turnColor.Opposite());
        if(Move.GetMoves(this).Length == 0)
        {
            if(_checkingPieces.Length == 0)
            {
                return new(move,MoveResult.Draw,takenPieceType,prevEnpassantSquare,prevCastlingRights);
            }
            if (turnColor == PieceColor.White)
            {
                return new(move,MoveResult.BlackVictory,takenPieceType,prevEnpassantSquare,prevCastlingRights);
            }
                return new(move,MoveResult.WhiteVictory,takenPieceType,prevEnpassantSquare,prevCastlingRights);
        }
        return new(move,MoveResult.None,takenPieceType,prevEnpassantSquare,prevCastlingRights);
    }

    public void UnmakeMove(Move move,MoveInfo moveInfo)
    {        
        Piece piece = (Piece)Square[move.endPos];
        PieceType pieceType = piece.pieceType;
        PieceColor color = piece.color;
        Square[move.startPos] = Square[move.endPos];
        Square[move.endPos] = moveInfo.takenPieceType is not null ? new((PieceType)moveInfo.takenPieceType,color.Opposite()) : null;
        EnPassantSquare = moveInfo.prevEnpassantSquare;
        CastlingRights = moveInfo.prevCastlingRights;
        switch (move.moveType)
        {
            case MoveType.KingsideCastle:
                Square[move.endPos+1] = new Piece(PieceType.Rook,color);
                Square[move.endPos-1] = null;
                break;
            case MoveType.QueensideCastle:
                Square[move.endPos-2] = new Piece(PieceType.Rook,color);
                Square[move.endPos+1] = null;
                break;
            case MoveType.EnPassant:
                Square[move.endPos + color.BackwardSquare()] = new Piece(PieceType.Pawn,color.Opposite());
                break;
            case MoveType.Promotion:
                Square[move.startPos] = new Piece(PieceType.Pawn,color);
                break;
        }
        if (pieceType == PieceType.King)
        {
            KingPositions[color] = move.startPos;
        }
        turnColor = turnColor.Opposite();
        // Get checks on the king and pinned pieces for the new board position
        (_checkingPieces,_pinnedPieces) = Move.GetAttacksAndPins(this,KingPositions[turnColor],turnColor.Opposite());
    }

    public Board(string FENstring)
    {
        Square = new Piece?[64];
        string[] FENstrings = FENstring.Split(' ');
        if(FENstrings.Length != 6){throw new ArgumentException("Invalid FEN string");}
        string BoardFENstring = FENstrings[0];
        string TurnFENstring = FENstrings[1];
        string CastlingFENstring = FENstrings[2];
        string EnPassantFENstring = FENstrings[3];
        string HalfTurnFENstring = FENstrings[4];
        string TurnCountFENstring = FENstrings[5];
        //Board
        ParseBoardFEN(BoardFENstring);
        //Turn
        turnColor = TurnFENstring switch
        {
            "w" => PieceColor.White,
            "b" => PieceColor.Black,
            _ => throw new ArgumentException("Invalid FEN string"),
        };
        //Castling
        CastlingRights = new();
        CastlingRights[PieceColor.White] = CastlingAvailability.Neither;
        CastlingRights[PieceColor.Black] = CastlingAvailability.Neither;
        if (CastlingFENstring.Contains('K'))
        {
            CastlingRights[PieceColor.White] |= CastlingAvailability.Kingside;
        }
        if (CastlingFENstring.Contains('Q'))
        {
            CastlingRights[PieceColor.White] |= CastlingAvailability.Queenside;
        }
        if (CastlingFENstring.Contains('k'))
        {
            CastlingRights[PieceColor.Black] |= CastlingAvailability.Kingside;
        }
        if (CastlingFENstring.Contains('q'))
        {
            CastlingRights[PieceColor.Black] |= CastlingAvailability.Queenside;
        }
        //En passant
        EnPassantSquare = StringToPos(EnPassantFENstring);
        //King positions
        KingPositions = new()
        {
            [PieceColor.White] = Array.FindIndex(Square,x => x == new Piece(PieceType.King,PieceColor.White)),
            [PieceColor.Black] = Array.FindIndex(Square,x => x == new Piece(PieceType.King,PieceColor.Black)),
        };
        if(KingPositions[PieceColor.White] == -1){throw new ArgumentException("Invalid FEN string");}
        if(KingPositions[PieceColor.Black] == -1){throw new ArgumentException("Invalid FEN string");}
    }

    private void ParseBoardFEN(string FENstring)
    {
        int rank = 7;
        int file = 0;
        foreach(char ch in FENstring)
        {
            if(rank < 0 || file > 8)
            {
                throw new ArgumentException("Invalid FEN string");
            }
            if(rank == 0 && file == 8)
            {
                return;
            }
            if(ch == '/')
            {
                if(file != 8)
                {
                    throw new ArgumentException("Invalid FEN string");
                }
                rank--;
                file = 0;
            }
            else if(char.IsDigit(ch))
            {
                int digit = ch - '0';
                file += digit;
                if(digit == 0 || file > 8)
                {
                    throw new ArgumentException("Invalid FEN string");
                }
            }
            else
            {
                if (!Piece.ChartoPiece.TryGetValue(char.ToUpper(ch), out PieceType value))
                {
                    throw new ArgumentException("Invalid FEN string");
                }
                bool isWhite = char.IsUpper(ch);
                Square[FileRankToPos(file,rank)] = new Piece(value,isWhite ? PieceColor.White : PieceColor.Black);
                file++;
            }
        }
    }

    public string DrawASCII()
    {
        StringBuilder stringBuilder = new();
        for(int i = 7; i >= 0; i--)
        {
            stringBuilder.Append($"{i+1} ");
            for(int j = 0; j < 8; j++)
            {
                Piece? square = Square[FileRankToPos(j,i)];
                if(square is Piece Nonemptysquare)
                {
                    PieceColor color = Nonemptysquare.color;
                    char piece = Piece.PiecetoChar[Nonemptysquare.pieceType];
                    stringBuilder.Append(color == PieceColor.White ? piece : char.ToLower(piece));
                    if(j < 7){stringBuilder.Append('|');}
                    continue;
                }
                stringBuilder.Append(' ');
                if(j < 7){stringBuilder.Append('|');}
            }
            if(i > 0)
            {
                stringBuilder.Append("\n  -+-+-+-+-+-+-+-");
            }
            stringBuilder.Append('\n');
        }
        stringBuilder.Append("  a b c d e f g h\n");
        stringBuilder.Append($"Turn: {turnColor.Stringify()}");
        return stringBuilder.ToString();
    }
}
