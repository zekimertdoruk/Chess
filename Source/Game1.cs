using System.Collections.Generic;
using System.Linq;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System.Reflection.Metadata;
using Microsoft.Xna.Framework.Input.Touch;

namespace Chess;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _virtualTarget;
    private const int VirtualWidth = 1920;
    private const int VirtualHeight = 1200;
    private const int boardTopLeftX = VirtualWidth / 2 - 480;
    private const int boardTopLeftY = VirtualHeight / 2 - 480;
    private Viewport viewport;
    private float scale;
    private int destW;
    private int destH;
    private int destX;
    private int destY;
    private Texture2D _pixel;
    private Texture2D _circle;
    private Texture2D _outline;
    private Texture2D _piecesSheet;
    private Color lightSquare = new(240, 217, 181);
    private Color darkSquare = new(181, 136, 99);
    private Board board;
    private int heldPiecePos = -1;
    private int promotingPos = -1;
    private MouseState _previousMouse;
    private MouseState _currentMouse;
    private int? _activeTouchId = null;
    private const int TileSize = 120; // 960x960 total board
    private Move[] validMoves = [];
    public readonly Dictionary<PieceType,int> PieceToSpriteSheet = new()
    {
        [PieceType.Pawn] = 5,
        [PieceType.King] = 0,
        [PieceType.Knight] = 3,
        [PieceType.Bishop] = 2,
        [PieceType.Rook] = 4,
        [PieceType.Queen] = 1,
    };

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        // TODO: Add your initialization logic here
        string InitialBoardFEN = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
        board = new Board(InitialBoardFEN);
        
        Window.ClientSizeChanged += OnResize;
        OnResize(null,null);

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData([Color.White]);

        _piecesSheet = Content.Load<Texture2D>("Piece_SpriteSheet");
        _circle = Content.Load<Texture2D>("Circle");
        _outline = Content.Load<Texture2D>("Outline");

        _virtualTarget = new RenderTarget2D(GraphicsDevice, VirtualWidth, VirtualHeight);
    }

    private void OnResize(object sender, EventArgs e)
    {
        viewport = GraphicsDevice.Viewport;
        scale = Math.Min((float)viewport.Width / VirtualWidth, (float)viewport.Height / VirtualHeight);
        destW = (int)(VirtualWidth * scale);
        destH = (int)(VirtualHeight * scale);
        destX = (viewport.Width - destW) / 2;
        destY = (viewport.Height - destH) / 2;
    }

    protected override void Update(GameTime gameTime)
    {
#if !__IOS__ && !BROWSER
        // Exit the game if the Back button (GamePad) or Escape key (Keyboard) is pressed.
        // (iOS does not allow programmatically closing an app.)
        if (GamePad.GetState(PlayerIndex.One).Buttons.Back == ButtonState.Pressed || Keyboard.GetState().IsKeyDown(Keys.Escape))
            Exit();
#endif

        if (!IsActive)
        {
            base.Update(gameTime);
            return;
        }

        _previousMouse = _currentMouse;
        _currentMouse = Mouse.GetState();
        TouchCollection touches = TouchPanel.GetState();
        bool useTouch = touches.Count > 0;
        if (useTouch)
        {
            HandleTouch(touches);
        }
        else
        {
            HandleMouse();
        }
        
        base.Update(gameTime);
    }
    
    private void HandleTouch(TouchCollection touches)
    {        
        if (_activeTouchId is not null)
        {
            if (touches.FindById((int)_activeTouchId,out TouchLocation touch))
            {
                if(touch.State == TouchLocationState.Released)
                {
                    Point touchPos = new((int)touch.Position.X,(int)touch.Position.Y);
                    Point virtualPos = new((int)((touchPos.X - destX) / scale), (int)((touchPos.Y - destY) / scale));
                    OnUnClick(virtualPos);
                }
            }
        }
        else
        {
            TouchLocation touch = touches.First();
            _activeTouchId = touch.Id;
            Point touchPos = new((int)touch.Position.X,(int)touch.Position.Y);
            Point virtualPos = new((int)((touchPos.X - destX) / scale), (int)((touchPos.Y - destY) / scale));
            OnClick(virtualPos);
        }
    }

    private void HandleMouse()
    {        
        bool startedHolding = _previousMouse.LeftButton == ButtonState.Released &&
                                _currentMouse.LeftButton == ButtonState.Pressed;
        bool stoppedHolding = _previousMouse.LeftButton == ButtonState.Pressed &&
                                _currentMouse.LeftButton == ButtonState.Released;
        Point mousePos = _currentMouse.Position;
        Point virtualPos = new((int)((mousePos.X - destX) / scale), (int)((mousePos.Y - destY) / scale));
        if (startedHolding)
        {
            OnClick(virtualPos);
        }
        if (stoppedHolding)
        {
            OnUnClick(virtualPos);
        }
    }

    private void OnClick(Point virtualPos)
    {            
        if (PointToFileRank(virtualPos, out int file, out int rank))
        {
            int piecePos = Board.FileRankToPos(file, rank);
            if (promotingPos != -1)
            {
                //Promotion
                if (file == Board.PosToFile(promotingPos))
                {
                    int rankDiff = Math.Abs(Board.PosToRank(promotingPos) - rank);
                    var promotionPiece = rankDiff switch
                    {
                        //Queen promotion
                        0 => PieceType.Queen,
                        //Rook promotion
                        1 => PieceType.Rook,
                        //Knight promotion
                        2 => PieceType.Knight,
                        //Bishop promotion
                        3 => PieceType.Bishop,
                        _ => PieceType.Pawn,
                    };
                    if (promotionPiece != PieceType.Pawn)
                    {
                        Move move = validMoves.First(move => move.endPos == promotingPos && move.promotionPiece == promotionPiece);
                        board.MakeMove(move);
                    }
                }
                promotingPos = -1;
                heldPiecePos = -1;
                validMoves = [];
                return;
            }
            if (!board.SquareIsFree(piecePos))
            {
                if (board.Square[piecePos]?.color == board.turnColor)
                {
                    heldPiecePos = piecePos;
                    validMoves = Move.GetMovesForPiece(board, heldPiecePos);
                }
            }
        }
    }

    private void OnUnClick(Point virtualPos)
    {
        if (PointToFileRank(virtualPos, out int file, out int rank))
        {
            int piecePos = Board.FileRankToPos(file, rank);
            //Make a move
            if (validMoves.Any(move => move.endPos == piecePos))
            {
                Move move = validMoves.First(move => move.endPos == piecePos);
                if (move.moveType != MoveType.Promotion)
                {
                    board.MakeMove(move);
                }
                else
                {
                    //Promotion
                    promotingPos = move.endPos;
                }
            }
        }
        if (promotingPos == -1)
        {
            heldPiecePos = -1;
            validMoves = [];
        }
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_virtualTarget);
        GraphicsDevice.Clear(Color.Gray);
        _spriteBatch.Begin();

        for (int rank = 0; rank < 8; rank++)
        {
            for (int file = 0; file < 8; file++)
            {
                // Draw tiles
                bool isLight = (rank + file) % 2 == 0;
                DrawBoard(_pixel,file,rank,isLight ? lightSquare : darkSquare);
                int pos = Board.FileRankToPos(file,rank);
                if (pos == heldPiecePos)
                {
                    // Don't draw the held piece here
                    continue;
                }
                // Draw pieces
                if (!board.SquareIsFree(pos))
                {
                    Piece piece = (Piece)board.Square[pos];
                    DrawBoardPiece(piece,file,rank,Color.White);
                }
                // Draw move annotations
                if (validMoves.Any(move => move.endPos == pos)){
                    DrawBoard(board.SquareIsFree(pos) ? _circle : _outline,file,rank,Color.Green * 0.5f);
                }
            }
        }
        if(heldPiecePos != -1 && promotingPos == -1)
        {
            // Draw held piece
            Piece piece = (Piece)board.Square[heldPiecePos];
            Rectangle spriteSheetRect = new(PieceToSpriteSheet[piece.pieceType] * TileSize,piece.color == PieceColor.White ? 0 : TileSize,TileSize,TileSize);
            TouchCollection touches = TouchPanel.GetState();
            Point virtualPos;
            if(touches.Count > 0)
            {
                TouchLocation touch = touches.First(touch => touch.Id == _activeTouchId);
                Point touchPos = new((int)touch.Position.X,(int)touch.Position.Y);
                virtualPos = new((int)((touchPos.X-destX)/scale),(int)((touchPos.Y-destY)/scale));
            }
            else
            {
                Point mousePos = _currentMouse.Position;
                virtualPos = new((int)((mousePos.X-destX)/scale),(int)((mousePos.Y-destY)/scale));
            }
            Rectangle boardRect = new(virtualPos.X - TileSize / 2, virtualPos.Y - TileSize / 2,TileSize,TileSize);
            _spriteBatch.Draw(_piecesSheet,boardRect,spriteSheetRect,Color.White);
        }
        if(promotingPos != -1)
        {
            // Draw promotion options
            var (file,rank) = Board.PosToFileRank(promotingPos);
            int direction = board.turnColor == PieceColor.White ? -1 : 1;
            DrawBoard(_pixel,file,rank,Color.White);
            DrawBoardPiece(new(PieceType.Queen,board.turnColor),file,rank,Color.White);
            DrawBoard(_pixel,file,rank + direction,Color.White);
            DrawBoardPiece(new(PieceType.Rook,board.turnColor),file,rank + direction,Color.White);
            DrawBoard(_pixel,file,rank + 2 * direction,Color.White);
            DrawBoardPiece(new(PieceType.Knight,board.turnColor),file,rank + 2 * direction,Color.White);
            DrawBoard(_pixel,file,rank + 3 * direction,Color.White);
            DrawBoardPiece(new(PieceType.Bishop,board.turnColor),file,rank + 3 * direction,Color.White);
        }
        _spriteBatch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Gray);
         
        _spriteBatch.Begin();
        _spriteBatch.Draw(_virtualTarget, new Rectangle(destX, destY, destW, destH), Color.White);
        _spriteBatch.End();
        base.Draw(gameTime);
    }

    private void DrawBoard(Texture2D texture,int file,int rank,Color color)
    {
        Rectangle boardRect = new(file * TileSize + boardTopLeftX, (7 - rank) * TileSize + boardTopLeftY, TileSize, TileSize);
        //Draw square
        _spriteBatch.Draw(texture, boardRect, color);
    }

    private void DrawBoardPiece(Piece piece,int file,int rank,Color color)
    {
        Rectangle spriteSheetRect = new(PieceToSpriteSheet[piece.pieceType] * TileSize,piece.color == PieceColor.White ? 0 : TileSize,TileSize,TileSize);
        Rectangle boardRect = new(file * TileSize + boardTopLeftX, (7 - rank) * TileSize + boardTopLeftY, TileSize, TileSize);
        //Draw square
        _spriteBatch.Draw(_piecesSheet, boardRect, spriteSheetRect, color);
    }

    private static bool PointToFileRank(Point point,out int file,out int rank)
    {           
        if(boardTopLeftX <= point.X && point.X <= boardTopLeftX + 8 * TileSize)
        {
            if(boardTopLeftY <= point.Y && point.Y <= boardTopLeftY + 8 * TileSize)
            {
                file = (point.X - boardTopLeftX) / TileSize;
                rank = 7 - ((point.Y - boardTopLeftY) / TileSize);
                return true;
            }
        }
        file = -1;rank = -1;
        return false;
    }
}
