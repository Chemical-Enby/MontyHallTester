using System.CommandLine;
using System.CommandLine.Parsing;
using System.ComponentModel;
using System.Security.Cryptography;

namespace MontyHall;

public class MontyHallTester
{
    // Must use thread-safe rand: https://web.archive.org/web/20160326010328/http://blogs.msdn.com/b/pfxteam/archive/2009/02/19/9434171.aspx
    private static readonly int DOOR_AMOUNT = 3;
    private static readonly int CORE_NUM = Environment.ProcessorCount;
    private static readonly decimal SWAPPING_PERCENTAGE = 66.6M;
    private static readonly decimal NOT_SWAPPING_PERCENTAGE = 33.3M;
    private static readonly int DEFAULT_GUESS_AMOUNT = 1000;

    private static bool MontyHallGame(bool isSwapping)
    {
        // doors - ((doors - no_remove)[0]) = doorsAtSwapTime
        HashSet<int> doorsAvailable = new HashSet<int> { 0, 1, 2 };
        HashSet<int> changingDoors = new HashSet<int> { 0, 1, 2 };
        int prizeDoor = Random.Shared.Next(DOOR_AMOUNT);   // Rand must be thread-safe
        int doorPicked = Random.Shared.Next(DOOR_AMOUNT);
        HashSet<int> doorsCantRemove = new HashSet<int> { doorPicked, prizeDoor };
        changingDoors.ExceptWith(doorsCantRemove);
        doorsAvailable.Remove(changingDoors.ElementAt(0));

        if (isSwapping)
        {
            doorsAvailable.Remove(doorPicked);
            return doorsAvailable.Contains(prizeDoor);
        }

        return doorPicked == prizeDoor;
    }

    private static int MontyHallRunner(int totalGuesses, bool isSwapping)
    {
        int tasksToSpawn = CORE_NUM > totalGuesses ? totalGuesses : CORE_NUM;

        int correctGuesses = 0;
        Task[] tasks = new Task[tasksToSpawn];

        // Make as many tasks as there are cores and run totalGuesses / coreNum amount of guesses on each one
        for (int taskNumber = 0; taskNumber < tasksToSpawn; taskNumber++)
        {
            tasks[taskNumber] = Task.Factory.StartNew(
                () =>
                {
                    for (int i = 0; i < (totalGuesses / tasksToSpawn); i++)
                    {
                        if (MontyHallGame(isSwapping))
                        {
                            Interlocked.Increment(ref correctGuesses);
                        }
                    }
                });
        }

        Task.WaitAll(tasks);
        return correctGuesses;
    }

    public static void Main(string[] args)
    {
        int totalGuesses = DEFAULT_GUESS_AMOUNT;

        RootCommand rootCommand = new("Program for simulating Monty Hall problem with and without swapping")
        {
            new Option<int>("--guesses")
            {
                Description = "Amount of guesses to simulate for both the swapping and non-swapping scenarios"
            }
        };

        rootCommand.SetAction(parseResult =>
        {
            totalGuesses = parseResult.GetValue<int>("--guesses");
        });

        ParseResult parseResult = rootCommand.Parse(args);
        parseResult.Invoke();

        if (totalGuesses < 0)
        {
            Console.WriteLine($"Invalid number of {totalGuesses}, defaulting to {DEFAULT_GUESS_AMOUNT}");
            totalGuesses = DEFAULT_GUESS_AMOUNT;
        }

        Console.WriteLine($"Number of guesses on each simulation: {totalGuesses}");

        Double swappingCorrectPercentage = (MontyHallRunner(totalGuesses, true) * 1.0 / (totalGuesses * 1.0)) * 100.0;
        Console.WriteLine($"Percentage of correct guesses when swapping: {swappingCorrectPercentage}% vs expected amount of {SWAPPING_PERCENTAGE}%");

        Double nonSwapCorrectPercentage = (MontyHallRunner(totalGuesses, false) * 1.0 / (totalGuesses * 1.0)) * 100.0;
        Console.WriteLine($"Percentage of correct guesses when not swapping: {nonSwapCorrectPercentage}% vs expected amount of {NOT_SWAPPING_PERCENTAGE}%");
    }
}
