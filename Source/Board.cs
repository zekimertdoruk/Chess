
using System;
using System.Text;

namespace Chess;

public class Board
{
    public Piece?[] Square;
    public PieceColor turnColor = PieceColor.White;

    public Board()
    {
        Square = new Piece?[64];
    }

    public static int PosToFile(int position) => position % 8;

    public static int PosToRank(int position) => position / 8;

    public static (int file,int rank) PosToFileRank(int position) => (position % 8,position / 8);

    public static int FileRankToPos(int file, int rank) => 8 * rank + file;

    public static bool ValidFileRank(int file,int rank) => 0 <= file && file < 8 && 0 <= rank && rank < 8;

    public bool SquareIsFree(int position) => Square[position] is null;

    public bool SquareHasColorPiece(int position,PieceColor color) => Square[position] is not null && Square[position]?.color == color;

    public bool TryMakeMove(Move move)
    {
        if (Move.GetMoves(this).Contains(move))
        {
            MakeMove(move);
            return true;
        }
        return false;
    }

    public void MakeMove(Move move)
    {
        //Use if it is known that move is a valid move
        //Needs modification when en passant,castling,promotion are implemented
        Square[move.endPos] = Square[move.startPos];
        Square[move.startPos] = null;
        turnColor = turnColor.Opposite();
    }

    public static bool TryParseSquare(string position,out int result)
    {
        result = 0;
        if(position.Length != 2){return false;}
        char fileChar = position[0];
        char rankChar = position[1];
        int file = fileChar - 'a';
        int rank = rankChar - '1';
        if (ValidFileRank(file, rank))
        {
            result = FileRankToPos(file,rank);
            return true;
        }
        return false;
    }

    public static Board FENToBoard(string FENstring)
    {
        Board board = new();
        string[] FENstrings = FENstring.Split(' ');
        if(FENstrings.Length != 6){throw new ArgumentException("Invalid FEN string");}
        string BoardFENstring = FENstrings[0];
        string TurnFENstring = FENstrings[1];
        string CastlingFENstring = FENstrings[2];
        string EnPassantFENstring = FENstrings[3];
        string HalfTurnFENstring = FENstrings[4];
        string TurnCountFENstring = FENstrings[5];
        board.ParseBoardFEN(BoardFENstring);
        board.turnColor = TurnFENstring switch
        {
            "w" => PieceColor.White,
            "b" => PieceColor.Black,
            _ => throw new ArgumentException("Invalid FEN string"),
        };
        return board;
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
