
using System;
using System.Collections.Generic;

namespace Chess;

public enum MoveType:byte
{
    Basic,
    KingsideCastle,
    QueensideCastle,
    InitialPawn,
    InitialKing,//TODO
    InitialRook,//TODO
    EnPassant,
    Promotion,
}

public readonly record struct Move
{
    public readonly int startPos;
    public readonly int endPos;
    public readonly MoveType moveType;
    public readonly PieceType promotionPiece;

    private Move(int startPos,int endPos,MoveType moveType = MoveType.Basic,PieceType promotionPiece = PieceType.Pawn)
    {
        this.startPos = startPos;
        this.endPos = endPos;
        this.moveType = moveType;
        this.promotionPiece = promotionPiece;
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
        int direction = pieceColor.ForwardSquare();
        bool lastRank = Board.PosToRank(position + direction) == pieceColor.Opposite().HomeRank();
        if (board.SquareIsFree(position + direction))
        {
            if(lastRank)
            {
                AddPromotionMoves(moves,ref count,position,position + direction);
            }
            else
            {
                moves[count++] = new Move(position,position + direction);
                bool firstMove = pieceColor == PieceColor.White ? rank == 1 : rank == 6;
                if (firstMove && board.SquareIsFree(position + 2*direction))
                {
                    moves[count++] = new Move(position,position + 2*direction,MoveType.InitialPawn);
                }   
            }
        }
        if (file != 0 && position + direction - 1 == board.EnPassantSquare)
        {
            moves[count++] = new Move(position,position + direction - 1, MoveType.EnPassant);
        }
        if (file != 7 && position + direction + 1 == board.EnPassantSquare)
        {
            moves[count++] = new Move(position,position + direction + 1, MoveType.EnPassant);
        }
        if (file != 0 && board.SquareHasColorPiece(position + direction - 1, pieceColor.Opposite()))
        {
            if(lastRank)
            {
                AddPromotionMoves(moves,ref count,position,position + direction - 1);
            }
            else
            {
                moves[count++] = new Move(position,position + direction - 1);
            }
        }
        if (file != 7 && board.SquareHasColorPiece(position + direction + 1, pieceColor.Opposite()))
        {
            if(lastRank)
            {
                AddPromotionMoves(moves,ref count,position,position + direction + 1);
            }
            else
            {
                moves[count++] = new Move(position,position + direction + 1);
            }
        }
        Array.Resize(ref moves,count);
        return moves;
    }

    private static void AddPromotionMoves(Move[] moves, ref int count, int position, int destination)
    {
        moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Queen);
        moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Rook);
        moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Knight);
        moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Bishop);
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
                moves[count++] = new Move(position,position + 2,MoveType.KingsideCastle);
            }
        }
        if((castlingAvailability & CastlingAvailability.Queenside) == CastlingAvailability.Queenside)
        {
            if (TryCastle([-1, -2, -3]))
            {
                moves[count++] = new Move(position,position - 2,MoveType.QueensideCastle);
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

    public override string ToString()
    {
        return $"{Board.PosToString(startPos)} -> {Board.PosToString(endPos)}, moveType = {moveType}" + (promotionPiece == PieceType.Pawn ? "" : promotionPiece);
    }
}