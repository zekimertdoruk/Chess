using System.Collections.Generic;
using System.Linq;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Chess;

public class Game1 : Game
{
    private GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch;
    private RenderTarget2D _virtualTarget;
    private const int VirtualWidth = 1920;
    private const int VirtualHeight = 1200;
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
    private Board board;
    private int heldPiece = -1;
    private MouseState _previousMouse;
    private MouseState _currentMouse;
    private const int TileSize = 120; // 640x640 total board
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

        if (IsActive)
        {
            _previousMouse = _currentMouse;
            _currentMouse = Mouse.GetState();
            bool startedHolding = _previousMouse.LeftButton == ButtonState.Released &&
                                  _currentMouse.LeftButton == ButtonState.Pressed;
            bool stoppedHolding = _previousMouse.LeftButton == ButtonState.Pressed &&
                                  _currentMouse.LeftButton == ButtonState.Released;
            (int x,int y) boardTopLeft = (VirtualWidth / 2 - 480,VirtualHeight / 2 - 480);
            Point pos = _currentMouse.Position;
            Point virtualPos = new((int)((pos.X-destX)/scale),(int)((pos.Y-destY)/scale));
            if (startedHolding)
            {
                if(boardTopLeft.x <= virtualPos.X && virtualPos.X <= boardTopLeft.x + 8 * TileSize)
                {
                    if(boardTopLeft.y <= virtualPos.Y && virtualPos.Y <= boardTopLeft.y + 8 * TileSize)
                    {
                        int file = (virtualPos.X - boardTopLeft.x) / TileSize;
                        int rank = 7 - ((virtualPos.Y - boardTopLeft.y) / TileSize);
                        int piecePos = Board.FileRankToPos(file,rank);
                        if (!board.SquareIsFree(piecePos))
                        {
                            if(board.Square[piecePos]?.color == board.turnColor)
                            {
                                heldPiece = piecePos;
                                validMoves = Move.GetMovesForPiece(board,heldPiece);
                            }
                        }
                    }
                }
            }
            if (stoppedHolding)
            {                
                if(boardTopLeft.x <= virtualPos.X && virtualPos.X <= boardTopLeft.x + 8 * TileSize)
                {
                    if(boardTopLeft.y <= virtualPos.Y && virtualPos.Y <= boardTopLeft.y + 8 * TileSize)
                    {
                        int file = (virtualPos.X - boardTopLeft.x) / TileSize;
                        int rank = 7 - ((virtualPos.Y - boardTopLeft.y) / TileSize);
                        int piecePos = Board.FileRankToPos(file,rank);
                        //Make a move
                        if (validMoves.Any(move => move.endPos == piecePos)){
                            Move move = validMoves.First(move => move.endPos == piecePos);
                            board.MakeMove(move);
                        }
                    }
                }
                heldPiece = -1;
                validMoves = [];
            }
        }

        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_virtualTarget);
        GraphicsDevice.Clear(Color.Gray);
        _spriteBatch.Begin();

        Color lightSquare = new(240, 217, 181);
        Color darkSquare = new(181, 136, 99);
        (int x,int y) boardTopLeft = (VirtualWidth / 2 - 480,VirtualHeight / 2 - 480);

        for (int rank = 0; rank < 8; rank++)
        {
            for (int file = 0; file < 8; file++)
            {
                bool isLight = (rank + file) % 2 == 0;
                Rectangle boardRect = new(file * TileSize + boardTopLeft.x, (7 - rank) * TileSize + boardTopLeft.y, TileSize, TileSize);
                //Draw square
                _spriteBatch.Draw(_pixel, boardRect, isLight ? lightSquare : darkSquare);
                //Draw piece on square
                int pos = Board.FileRankToPos(file,rank);
                if (pos == heldPiece)
                {
                    continue;
                }
                if (!board.SquareIsFree(pos))
                {
                    Piece piece = (Piece)board.Square[pos];
                    Rectangle spriteSheetRect = new(PieceToSpriteSheet[piece.pieceType] * TileSize,piece.color == PieceColor.White ? 0 : TileSize,TileSize,TileSize);
                    boardRect = new(file * TileSize + boardTopLeft.x, (7 - rank) * TileSize + boardTopLeft.y,TileSize,TileSize);
                    _spriteBatch.Draw(_piecesSheet,boardRect,spriteSheetRect,Color.White);
                }
                if (validMoves.Any(move => move.endPos == pos)){
                    Rectangle rect = new(file * TileSize + boardTopLeft.x, (7 - rank) * TileSize + boardTopLeft.y,TileSize,TileSize);
                    _spriteBatch.Draw(board.SquareIsFree(pos) ? _circle : _outline,rect,Color.Green * 0.5f);
                }
            }
        }
        if(heldPiece != -1)
        {
            Piece piece = (Piece)board.Square[heldPiece];
            Rectangle spriteSheetRect = new(PieceToSpriteSheet[piece.pieceType] * TileSize,piece.color == PieceColor.White ? 0 : TileSize,TileSize,TileSize);
            Point mousePos = _currentMouse.Position;
            Point virtualPos = new((int)((mousePos.X-destX)/scale),(int)((mousePos.Y-destY)/scale));
            Rectangle boardRect = new(virtualPos.X - TileSize / 2, virtualPos.Y - TileSize / 2,TileSize,TileSize);
            _spriteBatch.Draw(_piecesSheet,boardRect,spriteSheetRect,Color.White);
        }
        _spriteBatch.End();

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Gray);
         
        _spriteBatch.Begin();
        _spriteBatch.Draw(_virtualTarget, new Rectangle(destX, destY, destW, destH), Color.White);
        _spriteBatch.End();
        base.Draw(gameTime);
    }
}
