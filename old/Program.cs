using System;
using System.CommandLine;
using System.CommandLine.Parsing;
using chess;

class Program
{
    static int Main(string[] args)
    {
        Option<string> FEN = new("--fen")
        {
            Description = "FEN string for the initial board position"
        };
        Option<bool> NoUI = new("--noui")
        {
            Description = "Don't open UI"
        };

        RootCommand rootCommand = new("Chess app");
        rootCommand.Options.Add(FEN);
        rootCommand.Options.Add(NoUI);

        rootCommand.SetAction(parseResult =>
        {
            string? InitialBoardFEN = parseResult.GetValue(FEN);
            InitialBoardFEN = InitialBoardFEN is not null ? InitialBoardFEN : "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
            Board board;
            try{
                board = Board.FENToBoard(InitialBoardFEN);
            }
            catch
            {
                Console.WriteLine("Invalid FEN argument");
                return 1;
            }
            bool noUI = parseResult.GetValue(NoUI);
            if (!noUI)
            {        
                return 0;
            }
            while (true)
            {
                Console.WriteLine(board.Draw());
                string? input = Console.ReadLine();
                if (input is null) {break;}
                if (input == "quit" || input == "q") {break;}
                if (input == "") {continue;}
                string[] nums = input.Split(' ');
                if (!Board.TryParseSquare(nums[0], out int startPos))
                {
                    Console.WriteLine("Invalid input,try {startPos} {endPos}");
                }
                if (!Board.TryParseSquare(nums[1], out int endPos))
                {
                    Console.WriteLine("Invalid input,try {startPos} {endPos}");
                }
                if (board.TryMakeMove(new Move(startPos, endPos)))
                {
                    Console.WriteLine("Moved succesfully");
                }
                else
                {
                    Console.WriteLine("Invalid move");
                }
            }
            return 0;
        });

        ParseResult parseResult = rootCommand.Parse(args);
        return parseResult.Invoke();
    }
}