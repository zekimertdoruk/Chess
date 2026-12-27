
using System;
using System.Collections.Generic;

namespace Chess;

public readonly record struct Move
{
    public readonly int startPos;
    public readonly int endPos;
    public readonly bool KingsideCastleMove;
    public readonly bool QueensideCastleMove;
    public readonly bool InitialPawnMove;

    private Move(int startPos,int endPos,bool KingsideCastleMove = false,bool QueensideCastleMove = false,bool InitialPawnMove = false)
    {
        this.startPos = startPos;
        this.endPos = endPos;
        this.KingsideCastleMove = KingsideCastleMove;
        this.QueensideCastleMove = QueensideCastleMove;
        this.InitialPawnMove = InitialPawnMove;
    }

    /// <summary>
    /// Returns all moves for the current player
    /// </summary>
    public static Move[] GetMoves(Board board)
    {
        Move[] moves = new Move[300];//Upper bound for maximum number of moves
        int count = 0;
        for(int i = 0; i < 64; i++)
        {
            Piece? piece = board.Square[i];
            if(piece?.color == board.turnColor)
            {
                Move[] pieceMoves = GetMovesForPiece(board,i);
                Array.Copy(pieceMoves,0,moves,count,pieceMoves.Length);
                count += pieceMoves.Length;
            }
        }
        Array.Resize(ref moves,count);
        return moves;
    }

    // For pieces not on an edge:
    // +1 => one space right
    // -1 => one space left
    // +8 => one space up
    // +9 => one space up right
    // +7 => one space up left
    // -8 => one space down
    // -7 => one space down right
    // -9 => one space down left
    private static readonly Dictionary<PieceType,(int file,int rank)[]> DirectionalPieceDirections = new()
    {
        [PieceType.Rook] = [(1,0),(-1,0),(0,1),(0,-1)],
        [PieceType.Bishop] = [(1,1),(1,-1),(-1,1),(-1,-1)],
        [PieceType.Queen] = [(1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)],
    };

    private static readonly (int file,int rank)[] KingDirections = [(1,0),(-1,0),(0,1),(0,-1),(1,1),(1,-1),(-1,1),(-1,-1)];

    private static readonly (int file,int rank)[] KnightDirections = [(1,2),(-1,2),(2,1),(2,-1),(-2,1),(-2,-1),(1,-2),(-1,-2)];

    public static Move[] GetMovesForPiece(Board board,int position)
    {
        Piece? nullpiece = board.Square[position];
        if(nullpiece is Piece piece)
        {
            switch (piece.pieceType)
            {
                case PieceType.Pawn:
                    return GetMovesForPawn(board,position,piece.color);
                case PieceType.King:
                    return GetMovesForKing(board,position,piece.color);
                case PieceType.Knight:
                    return GetMovesForKnight(board,position,piece.color);
                case PieceType.Bishop or PieceType.Rook or PieceType.Queen:
                    return GetMovesForDirectionalPiece(board,position,piece);
            }
        }
        return [];
    }

    private static Move[] GetMovesForPawn(Board board, int position, PieceColor pieceColor)
    {
        //TODO promotions,en passant
        Move[] moves = new Move[12];// Maximum number of moves a pawn can make
        int count = 0;

        var (file,rank) = Board.PosToFileRank(position);
        int direction = pieceColor == PieceColor.White ? 8 : -8;
        if (board.SquareIsFree(position + direction))
        {
            moves[count++] = new Move(position,position + direction);
            bool firstMove = pieceColor == PieceColor.White ? rank == 1 : rank == 6;
            if (firstMove && board.SquareIsFree(position + 2*direction))
            {
                moves[count++] = new Move(position,position + 2*direction,InitialPawnMove:true);
            }
        }
        if (file != 0 && board.SquareHasColorPiece(position + direction - 1, pieceColor.Opposite()))
        {
            moves[count++] = new Move(position,position + direction - 1);
        }
        if (file != 7 && board.SquareHasColorPiece(position + direction + 1, pieceColor.Opposite()))
        {
            moves[count++] = new Move(position,position + direction + 1);
        }
        if(position + direction < 8 || position + direction >= 72)
        {//Promoting pawn
            throw new NotImplementedException("Promotion is not implemented");
        }
        Array.Resize(ref moves,count);
        return moves;
    }

    private static Move[] GetMovesForKing(Board board, int position, PieceColor pieceColor)
    {//TODO check for check,castling
        Move[] moves = new Move[8];// Maximum number of moves a king can make
        int count = 0;
        foreach(var (dirFile,dirRank) in KingDirections)
        {
            var (file,rank) = Board.PosToFileRank(position);
            (file,rank) = (file + dirFile,rank + dirRank);
            if(!Board.ValidFileRank(file,rank)){continue;}
            int nextPosition = Board.FileRankToPos(file,rank);
            if (!board.SquareHasColorPiece(nextPosition,pieceColor))
            {
                moves[count++] = new Move(position,nextPosition);
            }
        }
        CastlingAvailability castlingAvailability = board.CastlingAvailabilityDict[pieceColor];
        if((castlingAvailability & CastlingAvailability.Kingside) == CastlingAvailability.Kingside)
        {
            if (TryCastle([1, 2]))
            {
                moves[count++] = new Move(position,position + 2,KingsideCastleMove:true);
            }
        }
        if((castlingAvailability & CastlingAvailability.Queenside) == CastlingAvailability.Queenside)
        {
            if (TryCastle([-1, -2, -3]))
            {
                moves[count++] = new Move(position,position - 2,QueensideCastleMove:true);
            }
        }
        Array.Resize(ref moves,count);
        return moves;
        bool TryCastle(int[] castleSquares)
        {
            bool success = true;
            for(int i = 0; i < castleSquares.Length; i++)
            {
                if(!board.SquareIsFree(position + castleSquares[i]))
                {
                    success = false;
                }
            }
            return success;
        }
    }

    private static Move[] GetMovesForKnight(Board board, int position, PieceColor pieceColor)
    {
        Move[] moves = new Move[8];// Maximum number of moves a knight can make
        int count = 0;
        foreach(var (dirFile,dirRank) in KnightDirections)
        {
            var (file,rank) = Board.PosToFileRank(position);
            (file,rank) = (file + dirFile,rank + dirRank);
            if(!Board.ValidFileRank(file,rank)){continue;}
            int nextPosition = Board.FileRankToPos(file,rank);
            if (!board.SquareHasColorPiece(nextPosition,pieceColor))
            {
                moves[count++] = new Move(position,nextPosition);
            }
        }
        Array.Resize(ref moves,count);
        return moves;
    }

    private static Move[] GetMovesForDirectionalPiece(Board board,int position,Piece piece)
    {
        if (!DirectionalPieceDirections.TryGetValue(piece.pieceType, out (int,int)[] directions))
        {
            throw new Exception("Piece is not directional");
        }
        Move[] moves = new Move[27];// Maximum number of moves a queen can make
        int count = 0;
        foreach(var (dirFile,dirRank) in directions)
        {
            var (file,rank) = Board.PosToFileRank(position);
            while(Board.ValidFileRank(file + dirFile,rank + dirRank))
            {
                (file,rank) = (file + dirFile,rank + dirRank);
                int nextPosition = Board.FileRankToPos(file,rank);
                if (!board.SquareHasColorPiece(nextPosition,piece.color))
                {
                    moves[count++] = new Move(position,nextPosition);
                }
                if (!board.SquareIsFree(nextPosition))
                {
                    break;
                }
            }
        }
        Array.Resize(ref moves,count);
        return moves;
    }
}