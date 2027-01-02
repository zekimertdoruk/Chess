
using System;
using System.Collections.Generic;
using System.Linq;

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
    
    //Private constructor,only valid moves can be constructed for a given board
    private Move(int startPos,int endPos,MoveType moveType = MoveType.Basic,PieceType promotionPiece = PieceType.Pawn)
    {
        this.startPos = startPos;
        this.endPos = endPos;
        this.moveType = moveType;
        this.promotionPiece = promotionPiece;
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

    public static (int[][] attackingPieces,(int pinnedPiece,int[] pinSquares)[] pinnedPieces) GetAttacksAndPins(Board board,int kingPosition, PieceColor byColor)
    {
        int[][] attackingPieces = new int[8][];
        int attackingCount = 0;
        (int pinnedPiece,int[] pinSquares)[] pinnedPieces = new (int pinnedPiece,int[] pinSquares)[8];
        int pinnedCount = 0;
        var (file,rank) = Board.PosToFileRank(kingPosition);

        // 1. Knight offsets
        foreach(var (dirFile,dirRank) in KnightDirections)
        {
            var (attackFile,attackRank) = (file + dirFile,rank + dirRank);
            if(!Board.ValidFileRank(attackFile,attackRank)){continue;}
            int attackPosition = Board.FileRankToPos(attackFile,attackRank);
            if (board.SquareHasPiece(attackPosition,new(PieceType.Knight,byColor)))
            {
                attackingPieces[attackingCount++] = [attackPosition];
            }
        }

        // 2. Pawn capture offsets (relative to byColor)
        int direction = byColor.BackwardSquare();
        if (file != 0 && board.SquareHasPiece(kingPosition + direction + 1, new(PieceType.Pawn,byColor)))
        {
            attackingPieces[attackingCount++] = [kingPosition + direction + 1];
        }
        if (file != 7 && board.SquareHasPiece(kingPosition + direction - 1, new(PieceType.Pawn,byColor)))
        {
            attackingPieces[attackingCount++] = [kingPosition + direction - 1];
        }

        // 3. King adjacent offsets
        foreach(var (dirFile,dirRank) in KingDirections)
        {
            var (attackFile,attackRank) = (file + dirFile,rank + dirRank);
            if(!Board.ValidFileRank(attackFile,attackRank)){continue;}
            int attackPosition = Board.FileRankToPos(attackFile,attackRank);
            if (board.SquareHasPiece(attackPosition,new(PieceType.King,byColor)))
            {
                attackingPieces[attackingCount++] = [attackPosition];
            }
        }

        // 4. Orthogonal rays (Rook/Queen)
        GetDirectionalAttacks(PieceType.Rook);

        // 5. Diagonal rays (Bishop/Queen)
        GetDirectionalAttacks(PieceType.Bishop);

        Array.Resize(ref attackingPieces,attackingCount);
        Array.Resize(ref pinnedPieces,pinnedCount);
        return (attackingPieces,pinnedPieces);

        void GetDirectionalAttacks(PieceType pieceType)
        {
            foreach(var (dirFile,dirRank) in DirectionalPieceDirections[pieceType])
            {
                var (attackFile,attackRank) = Board.PosToFileRank(kingPosition);
                List<int> attackSquares = new(8);
                while(Board.ValidFileRank(attackFile + dirFile,attackRank + dirRank))
                {
                    (attackFile,attackRank) = (attackFile + dirFile,attackRank + dirRank);
                    int attackPosition = Board.FileRankToPos(attackFile,attackRank);
                    attackSquares.Add(attackPosition);
                    if (board.SquareHasColorPiece(attackPosition,byColor))
                    {
                        PieceType attackingPieceType = (PieceType)board.Square[attackPosition]?.pieceType;
                        if(attackingPieceType == PieceType.Queen || attackingPieceType == pieceType)
                        {
                            attackingPieces[attackingCount++] = [.. attackSquares];
                        }
                        break;
                    }
                    if (board.SquareHasColorPiece(attackPosition,byColor.Opposite()))
                    {
                        //Check for pin
                        int pinPosition = attackPosition;
                        attackSquares.Remove(pinPosition);
                        while(Board.ValidFileRank(attackFile + dirFile,attackRank + dirRank))
                        {
                            (attackFile,attackRank) = (attackFile + dirFile,attackRank + dirRank);
                            int pinnerPosition = Board.FileRankToPos(attackFile,attackRank);
                            attackSquares.Add(pinnerPosition);
                            if (board.SquareHasColorPiece(pinnerPosition,byColor))
                            {
                                PieceType attackingPieceType = (PieceType)board.Square[pinnerPosition]?.pieceType;
                                if(attackingPieceType == PieceType.Queen || attackingPieceType == pieceType)
                                {
                                    pinnedPieces[pinnedCount++] = (pinPosition,[.. attackSquares]);
                                }
                                break;
                            }
                            if (!board.SquareIsFree(pinnerPosition))
                            {
                                break;
                            }
                        }
                        break;
                    }
                }
            }
        }
    }

    public static bool SquareIsAttacked(Board board,int position, PieceColor byColor)
    {
        return GetAttacksAndPins(board,position,byColor).attackingPieces.Length > 0;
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

    public static Move[] GetMovesForPiece(Board board,int position)
    {
        if(board.Square[position] is null)
        {
            return [];
        }
        Piece piece = (Piece)board.Square[position];
        if(board.CheckingPieces.Length > 1)
        {
            if(piece.pieceType != PieceType.King)
            {
                //If there are multiple pieces checking the king,
                //only the king can move
                return [];
            }
        }
        return piece.pieceType switch
        {
            PieceType.Pawn => GetMovesForPawn(board, position, piece.color),
            PieceType.King => GetMovesForKing(board, position, piece.color, false),
            PieceType.Knight => GetMovesForKnight(board, position, piece.color),
            PieceType.Bishop or PieceType.Rook or PieceType.Queen => GetMovesForDirectionalPiece(board, position, piece),
            _ => [],
        };
    }

    private static bool FilterForChecksAndPins(Board board, Move move)
    {
        // If there is a check:
        // Can only move to block the check or take the checking piece
        // If pinned:
        // Can only move along pin

        // Previously checked if there were multiple attacking pieces
        if(board.CheckingPieces.Length != 0)
        {
            int[] checkSquares = board.CheckingPieces.First();
            if (!checkSquares.Contains(move.endPos))
            {
                return false;
            }
        }
        if(board.PinnedPieces.Any(pin => pin.PinnedPiece == move.startPos))
        {
            int[] pinSquares = board.PinnedPieces.First(pin => pin.PinnedPiece == move.startPos).PinSquares;
            if (!pinSquares.Contains(move.endPos))
            {
                return false;
            }
        }
        return true;
    }

    private static Move[] GetMovesForPawn(Board board, int position, PieceColor pieceColor)
    {
        Move[] moves = new Move[12];// Maximum number of moves a pawn can make
        int count = 0;

        var (file,rank) = Board.PosToFileRank(position);
        int direction = pieceColor.ForwardSquare();
        bool lastRank = rank == (pieceColor == PieceColor.White ? 6 : 1);
        bool firstMove = rank == (pieceColor == PieceColor.White ? 1 : 6);
        if (board.SquareIsFree(position + direction))
        {
            AddMoves(position,position + direction);
            if (firstMove && board.SquareIsFree(position + 2 * direction))
            {
                moves[count++] = new Move(position,position + 2 * direction,MoveType.InitialPawn);
            }   
        }
        if (file != 0 && board.SquareHasColorPiece(position + direction - 1, pieceColor.Opposite()))
        {
            AddMoves(position,position + direction - 1);
        }
        if (file != 7 && board.SquareHasColorPiece(position + direction + 1, pieceColor.Opposite()))
        {
            AddMoves(position,position + direction + 1);
        }
        // En passant
        if (file != 0 && position + direction - 1 == board.EnPassantSquare)
        {
            moves[count++] = new Move(position,position + direction - 1, MoveType.EnPassant);
        }
        if (file != 7 && position + direction + 1 == board.EnPassantSquare)
        {
            moves[count++] = new Move(position,position + direction + 1, MoveType.EnPassant);
        }
        Array.Resize(ref moves,count);
        return [.. moves.Where(move => FilterForChecksAndPins(board,move))];

        void AddMoves(int position, int destination)
        {
            if(lastRank)
            {
                moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Queen);
                moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Rook);
                moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Knight);
                moves[count++] = new Move(position,destination,MoveType.Promotion,PieceType.Bishop);
            }
            else
            {
                moves[count++] = new Move(position,destination);
            }
        }
    }

    private static Move[] GetMovesForKing(Board board, int position, PieceColor pieceColor, bool inCheck)
    {
        Move[] moves = new Move[8];// Maximum number of moves a king can make
        int count = 0;
        foreach(var (dirFile,dirRank) in KingDirections)
        {
            var (file,rank) = Board.PosToFileRank(position);
            (file,rank) = (file + dirFile,rank + dirRank);
            if(!Board.ValidFileRank(file,rank)){continue;}
            int nextPosition = Board.FileRankToPos(file,rank);
            if (!board.SquareHasColorPiece(nextPosition,pieceColor) && !SquareIsAttacked(board, nextPosition, pieceColor.Opposite()))
            {
                moves[count++] = new Move(position,nextPosition);
            }
        }
        if (inCheck)
        {
            Array.Resize(ref moves,count);
            return moves;
        }
        CastlingAvailability castlingAvailability = board.CastlingRights[pieceColor];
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
            for(int i = 0; i < castleSquares.Length; i++)
            {
                if(i < 2 && SquareIsAttacked(board, position + castleSquares[i], pieceColor.Opposite()))
                {
                    return false;
                }
                if(!board.SquareIsFree(position + castleSquares[i]))
                {
                    return false;
                }
            }
            return true;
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
        return [.. moves.Where(move => FilterForChecksAndPins(board,move))];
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
        return [.. moves.Where(move => FilterForChecksAndPins(board,move))];
    }

    public override string ToString()
    {
        return $"{Board.PosToString(startPos)} -> {Board.PosToString(endPos)}, moveType = {moveType}" + (promotionPiece == PieceType.Pawn ? "" : promotionPiece);
    }
}