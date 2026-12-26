using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Sockets;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Linq;


//Let's fucking go yo!
namespace Poker
{


    public class Card
    {
        private Int32 face;
        private Int32 suit;

        public Card(Int32 cardFace, Int32 cardSuit)
        {
            face = cardFace;
            suit = cardSuit;
        }

        public override string ToString()
        {
            return face + "," + suit;
        }
    }

    //Easy way to do a collection of cards
    public class Deck
    {
        private Card[] deck;
        private Int32 currentCard;
        public const Int32 cardAmount = 52;
        private Random ranCard;

        public Deck()
        {

            Int32[] faces = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 };
            Int32[] suits = { 1, 2, 3, 4 };


            deck = new Card[cardAmount];
            currentCard = 0;
            ranCard = new Random();
            for (int count = 0; count < deck.Length; count++)//Creates deck
            {
                deck[count] = new Card(faces[count % 13], suits[count / 13]);
            }
        }

        public void Shuffle()
        {
            currentCard = 0;
            for (int i = 0; i < deck.Length; i++)
            {
                Int32 j = ranCard.Next(cardAmount);
                Card temp = deck[i];
                deck[i] = deck[j]; //shuffles a random card to an iterating spot
                deck[j] = temp; //shuffles an iterating card to a random spot
            }
        }

        public Card GenerateCard()
        {
            if (currentCard < 52)
                return deck[currentCard++];
            else
                return null;
        }


        public Card[,] PlayerHands(int playerAmount)
        {
            Card[,] hands = new Card[playerAmount, 2];

            for (int i = 0; i < playerAmount; i++)
            {
                for (int j = 0; j < 2; j++)
                {
                    hands[i, j] = GenerateCard();
                }
            }
            return hands;
        }

        public Card[] BuildBoard()
        {
            Card[] hands = new Card[5];
            for (int i = 0; i < 5; i++)
            {
                hands[i] = GenerateCard();
            }
            return hands;
        }
        public Card[] Hand(int playerNum, Card[,] hands)
        {
            Card[] tempHand = new Card[2];

            for (int i = 0; i < 2; i++)
            {
                tempHand[i] = hands[playerNum - 1, i];
            }
            return tempHand;
        }
        public Int32[] CardToIntArray(Card element)
        {
            string hand0 = element.ToString();
            string[] hand1 = hand0.Split(',');
            Int32[] myInts = Array.ConvertAll(hand1, int.Parse);
            return myInts;
        }
    }

    public class Program
    {
        static string CardToName(Card element)
        {
            String[] suitNames = { "Spades", "Hearts", "Clubs", "Diamonds" };
            String[] faceNames = { "Ace", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Jack", "Queen", "King" };
            string hand0 = element.ToString();
            string[] hand1 = hand0.Split(',');
            Int32[] tempInts = Array.ConvertAll(hand1, int.Parse);
            return faceNames[tempInts[0]-1] + " of " + suitNames[tempInts[1]-1];
        }

        static void PrintHandFromArray(Card[,] hands, Int32 slot = 0)
        {
            string[] tempHand = new string[2];
            Console.WriteLine("Your hand:");
            for (int i = 0; i < 2; i++)
            {
                tempHand[i] = CardToName(hands[slot, i]);
            }
            Console.WriteLine(tempHand[0] + " and " + tempHand[1]);
        }
        static void Print(string element)
        {
            Console.WriteLine(element);
        }

        static Card[] HandfromArray(Card[,] hands, int slot)
        {
            Card[] tempHand = new Card[2];
            for (int i = 0; i < 2; i++)
            {
                tempHand[i] = hands[slot, i];
            }
            return tempHand;
        }

        static void PrintHand(Card[] hands)
        {
            string[] tempHand = new string[hands.Length];
            //Console.WriteLine("Your hand:");
            for (int i = 0; i < hands.Length; i++)
            {
                tempHand[i] = CardToName(hands[i]);
            }
            Console.WriteLine("Your hand: " + tempHand[0] + " and " + tempHand[1]);
        }

        static void printBoard(Card[] board, int amount)
        {
            string[] tempBoard = new string[amount];
            for (int i = 0; i < amount; i++)
            {
                tempBoard[i] = CardToName(board[i]);
            }
            Console.WriteLine("The board: ");
            for(int i = 0; i < amount - 1; i++)
            {
                Console.Write(tempBoard[i].ToString());
                Console.Write(",");
            }
            Console.WriteLine(tempBoard[amount-1].ToString());
        }


        //A player can still do something if they are in the round and have money left
        static bool CanAct(Int32[,] players, Int32 i)
        {
            return players[i, 1] == 4 && players[i, 0] > 0;
        }

        //The next player after 'from' who isn't out of the game
        static Int32 NextPlayer(Int32[,] players, Int32 from)
        {
            Int32 playerAmount = players.GetLength(0);
            Int32 i = (from + 1) % playerAmount;
            while (players[i, 1] == 3)
            {
                i = (i + 1) % playerAmount;
            }
            return i;
        }

        public static void Main()
        {

            //Menu options
            Console.WriteLine("1. Join Game\n2. Host Game");
            string pick;
            pick = Console.ReadLine();
            Console.Clear();
            IPAddress ip;
            Console.Clear();
            //Console.ReadLine();

            switch (pick)
            {
                case "1"://CLIENT
                    Client connection = new Client();
                    while (true)
                    {
                        Console.WriteLine("Enter IP of game host: ");
                        string ipstring = Console.ReadLine();
                        Console.Clear();
                        if (IPAddress.TryParse(ipstring, out ip))
                        {
                            break;
                        }
                    }
                    try
                    {
                        Console.WriteLine("Attempting Connection...");
                        connection.connect(ip);
                    }
                    catch (SocketException)
                    {
                        Console.WriteLine("Connection timed out. Server is unavailable.\nPress ANY key to continue");
                        Console.ReadKey();
                        Console.Clear();
                        goto case "1";
                    }
                    Console.Clear();
                    Console.WriteLine("Connection successful! Waiting for host to start.");
                    connection.receiveString();
                    Console.Clear();
                    ////////////////////
                    /// GAME RUNNING ///
                    ////////////////////

                    Int32 playerCount = connection.receiveInt();
                    Console.WriteLine(playerCount.ToString() + " players");
                    Int32 toCall = 0;
                    Int32 currentBet = 0;
                    Int32 money = connection.receiveInt();
                    Console.WriteLine("Your cash: " + money.ToString());
                    Card[] hand = new Card[2];
                    Card[] board = new Card[5];
                    Int32 allCash = 0;
                    Int32 cardsDisplayed;

                    Int32[,] playerList = new Int32[playerCount,5];
                    string tempString;
                    string[] displayedPlayers;
                    while (true)
                    {
                        tempString = connection.receiveString();
                        if (tempString == "TURN")
                        {
                            //Options need to be implemented in the display
                            //1 = check, 2= call, 3= raise, 4= fold
                            toCall = connection.receiveInt();
                            Console.WriteLine("To call: " + toCall.ToString());
                            Console.WriteLine("Input number: 1 = Check, 2= Call, 3= Raise, 4 = Fold");
                            picking:
                            string answer = Console.ReadLine();

                            switch (answer)
                            {
                                case "1":
                                    if (toCall == 0)
                                    {
                                        connection.sendString("CHCK");
                                    }
                                    else
                                    {
                                        Console.WriteLine("You can't check, pick your option again.");
                                        goto picking;
                                    }
                                    break;
                                case "2":
                                    connection.sendString("CALL");
                                    break;
                                case "3":
                                    if (money < toCall + 1)
                                    {
                                        Console.WriteLine("You don't have enough money left for that, pick your option again.");
                                        goto picking;
                                    }
                                    Console.WriteLine("Amount (minimum " + (toCall + 1).ToString() + ", maximum " + money.ToString() + "): ");
                                    Int32 raise;
                                    if (Int32.TryParse(Console.ReadLine(), out raise) && raise > toCall && raise <= money)
                                    {
                                        connection.sendString("RAIS");
                                        connection.sendInt(raise);
                                    }
                                    else
                                    {
                                        Console.WriteLine("Not a valid amount, pick your option again.");
                                        goto picking;
                                    }
                                    break;
                                case "4":
                                    connection.sendString("FOLD");
                                    break;
                                default:
                                    Console.WriteLine("Invalid input");
                                    goto picking;
                            }
                        }
                        else if (tempString == "SMLL")
                        {
                            Console.WriteLine("You are the small blind.");
                        }
                        else if (tempString == "BIGB")
                        {
                            Console.WriteLine("You are the big blind.");
                        }
                        else if (tempString == "KILL")
                        {
                            Console.WriteLine("You are out of the game. Press ENTER to close.");
                            Console.ReadLine();
                            break;
                        }
                        else if (tempString == "PING")
                        {
                            //Console.Clear();
                            //Player count
                            playerCount = connection.receiveInt();
                            displayedPlayers = new string[playerCount];
                            //Client money
                            money = connection.receiveInt();
                            Console.WriteLine("Money: " + money.ToString());
                            //Betting values for players
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                playerList[i, 0] = connection.receiveInt();
                            }
                            //Sockets for players
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                playerList[i, 2] = connection.receiveInt();
                            }
                            //Current bet
                            currentBet = connection.receiveInt();
                            Console.WriteLine("Current bet: " + currentBet);
                            //Pool amount
                            allCash = connection.receiveInt();
                            Print("Pool: " + allCash.ToString());
                            //Cash for everyone
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                playerList[i, 3] = connection.receiveInt();
                            }
                            //Status flags
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                playerList[i, 1] = connection.receiveInt();
                            }
                            //Cards of board to display
                            cardsDisplayed = connection.receiveInt();
                            PrintHand(hand);
                            if(cardsDisplayed > 2) { printBoard(board, cardsDisplayed); }
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                displayedPlayers[i] = "Player " + (playerList[i, 2] + 1).ToString() + ": Money - " + playerList[i, 3].ToString();
                                if (playerList[i, 1] == 3)
                                {
                                    displayedPlayers[i] += ", Out";
                                }
                                else if (playerList[i, 1] != 4)
                                {
                                    displayedPlayers[i] += ", Folded";
                                }
                                else
                                {
                                    displayedPlayers[i] += ", Bet - " + playerList[i, 0].ToString();
                                }
                                Print(displayedPlayers[i]);
                            }
                        }
                        else if (tempString == "HAND") //Recieves hand
                        {
                            for (int i = 0; i < 2; i++)
                            {
                                hand[i] = connection.receiveCard();
                            }
                            PrintHand(hand);
                        }
                        else if (tempString == "BORD") //recieves board
                        {
                            for (Int32 i = 0; i < 5; i++)
                            {
                                board[i] = connection.receiveCard();
                            }
                        }
                        else if (tempString == "WINR")
                        {
                            Int32 winner = connection.receiveInt();
                            Int32 winnings = connection.receiveInt();
                            printBoard(board, 5);
                            Console.WriteLine("Player " + (winner + 1).ToString() + " has won, and takes " + winnings.ToString());
                        }
                    }

                    break;
                case "2": //HOST
                    Int32 playerAmount;
                    Int32 initialMoney;
                    Int32 round = 1;
                    Int32[] bets;
                    Int32 pool = 0;
                    Deck mainDeck = new Deck();
                    mainDeck.Shuffle();
                    
                    //Set IP address to host on
                    while (true)
                    {
                        Console.WriteLine("Your local IP: " + Game.getLocalIP().ToString());
                        Console.WriteLine("Enter IP to host on, 'local' for local ip: ");
                        string ipstring = Console.ReadLine();
                        Console.Clear();
                        if (ipstring == "local")
                        {
                            if (IPAddress.TryParse(Game.getLocalIP().ToString(), out ip))
                            {
                                break;
                            }
                        }
                        else if (IPAddress.TryParse(ipstring, out ip))
                        {
                            break;
                        }
                    }

                    //Set player amount
                    while (true)
                    {
                        Console.WriteLine("Enter amount of players (max 16): ");
                        string setplayers = Console.ReadLine();
                        Console.Clear();
                        try
                        {
                            playerAmount = Convert.ToInt32(setplayers);
                            if (playerAmount > 16 || playerAmount < 2)
                            {
                                continue;
                            }
                            break;
                        }
                        catch (FormatException)
                        {
                            continue;
                        }
                    }

                    //Set amount of money you start with
                    while (true)
                    {
                        Console.WriteLine("Enter initial amount of money: ");
                        string setmoney = Console.ReadLine();
                        Console.Clear();
                        try
                        {
                            initialMoney = Convert.ToInt32(setmoney);
                            if (initialMoney > 10000000 || initialMoney < 1000)
                            {
                                continue;
                            }
                            break;
                        }
                        catch (OverflowException)
                        {
                            initialMoney = 10000000;
                        }
                        catch (FormatException)
                        {
                            continue;
                        }
                    }

                    //Creates a tracking array for the players, noting the amount of money the have as well as being used to keep general statistics for running the game.
                    //[player, 0] for money, [player, 1] for status flags, [player, 2] for associated socket to tie it into the network system
                    Int32[,] players = new Int32[playerAmount,3];
                    for (Int32 i = 0; i < playerAmount; i++)
                    {
                        players[i,0] = initialMoney;

                        //Flag for status checks, big blind, small blind and bankruptcy
                        //0 = nothing, 1 = small blind, 2 = big blind, 3 = shit  creek without a paddle, 4 = in-round
                        players[i, 1] = 0;
                    }

                    //Accepts players, by looping until everyone is in.
                    //Will look smooth when running, .acceptPlayer will wait for ~30 seconds before letting the program continue, unless someone tries to connect
                    Server server = new Server(ip);
                    server.listen();
                    while (true)
                    {
                        Console.Clear();
                        if (playerAmount == server.players)
                        {
                            break;
                        }
                        Console.WriteLine("Your local IP: " + Game.getLocalIP().ToString());
                        Console.WriteLine("Waiting for " + (playerAmount - server.players).ToString() + " more players.\nCurrent players:");
                        server.acceptPlayer(server.players);
                        players[server.players - 1, 2] = server.players - 1;

                    }

                    server.sendStringToAll("START");
                    server.sendIntToAll(playerAmount);
                    server.sendIntToAll(initialMoney);
                    
                    
                    ////////////////////////////
                    /// RUNS THE ACTUAL GAME ///
                    ////////////////////////////

                    bool running = true;
                    Int32 smallBlind = -1;
                    while (running)
                    {
                        mainDeck.Shuffle();
                        Card[,] hands = mainDeck.PlayerHands(playerAmount);
                        //Plank is board, know your synonyms
                        Card[] plank = mainDeck.BuildBoard();

                        //Everyone who isn't out is in the round
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] != 3)
                            {
                                players[i, 1] = 4;
                            }
                        }

                        //Send hands to all players
                        server.sendStringToAll("HAND");
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            for (int j = 0; j < 2; j++)
                            {
                                server.sendCard(hands[i, j], i);
                            }
                        }

                        //Send board to players
                        server.sendStringToAll("BORD");
                        for(int i = 0; i < playerAmount; i++)
                        {
                            for (int j = 0; j < 5; j++)
                            {
                                server.sendCard(plank[j], i);
                            }
                        }

                        //Assigns big and small blinds
                        smallBlind = NextPlayer(players, smallBlind);
                        Int32 bigBlind = NextPlayer(players, smallBlind);
                        server.sendString("SMLL", smallBlind);
                        server.sendString("BIGB", bigBlind);

                        /////////////////////////
                        /// ROUNDS BEGIN HERE ///
                        /////////////////////////

                        //bets is what each player has put in during this whole hand
                        bets = new Int32[playerAmount];
                        pool = 0;

                        //Big blind and small blind
                        bets[smallBlind] = Math.Min(100, players[smallBlind, 0]);
                        bets[bigBlind] = Math.Min(200, players[bigBlind, 0]);
                        players[smallBlind, 0] -= bets[smallBlind];
                        players[bigBlind, 0] -= bets[bigBlind];
                        pool = bets.Sum();

                        for (round = 1; round < 5; round++)
                        {
                            //Before the flop the player after the big blind starts, afterwards the small blind does
                            //(with only two players left it's the other way around)
                            Int32 cP;
                            if (round == 1)
                            {
                                cP = NextPlayer(players, bigBlind);
                            }
                            else
                            {
                                Int32 alive = Enumerable.Range(0, playerAmount).Count(i => players[i, 1] != 3);
                                cP = alive == 2 ? bigBlind : smallBlind;
                            }

                            //How many players still have to act before the betting round is over
                            Int32 waiting = Enumerable.Range(0, playerAmount).Count(i => CanAct(players, i));

                            for (; waiting > 0 && Enumerable.Range(0, playerAmount).Count(i => players[i, 1] == 4) > 1; cP = (cP + 1) % playerAmount)
                            {
                                if (!CanAct(players, cP))
                                {
                                    continue;
                                }
                                Int32 callAmount = bets.Max() - bets[cP];
                                //Nobody left to bet against
                                if (callAmount == 0 && Enumerable.Range(0, playerAmount).Count(i => CanAct(players, i)) == 1)
                                {
                                    break;
                                }

                                //Update board for everyone here.
                                server.sendStringToAll("PING");
                                //Player count
                                server.sendIntToAll(playerAmount);
                                //Send client money
                                for (Int32 i = 0; i < playerAmount; i++)
                                {
                                    server.sendInt(players[i, 0], players[i, 2]);
                                }
                                //Bet amounts for all players
                                for (Int32 i = 0; i < playerAmount; i++)
                                {
                                    server.sendIntToAll(bets[i]);
                                }
                                //Sockets are sent
                                for (Int32 i = 0; i < playerAmount; i++)
                                {
                                    server.sendIntToAll(players[i, 2]);
                                }
                                //Current bet
                                server.sendIntToAll(bets.Max());
                                //Pool amount
                                server.sendIntToAll(pool);
                                //Cash for all players
                                for (Int32 i = 0; i < playerAmount; i++)
                                {
                                    server.sendIntToAll(players[i, 0]);
                                }
                                //Status flags
                                for (Int32 i = 0; i < playerAmount; i++)
                                {
                                    server.sendIntToAll(players[i, 1]);
                                }
                                //Displayed cards this round
                                server.sendIntToAll(round == 1 ? 0 : round + 1);

                                server.sendString("TURN", players[cP, 2]);
                                server.sendInt(callAmount, players[cP, 2]);

                                //Tager imod input fra spillere, går ud fra at clients'ne ved hvad de laver så serveren ikke behøver at sende beskeder frem og tilbage indtil den får et gyldigt svar
                                string answer = server.receiveString(players[cP, 2]);
                                Int32 temp;
                                waiting--;
                                switch (answer)
                                {
                                    case "RAIS":
                                        temp = Math.Min(server.receiveInt(players[cP, 2]), players[cP, 0]);
                                        players[cP, 0] -= temp;
                                        bets[cP] += temp;
                                        pool += temp;
                                        //Everyone else has to answer the raise
                                        if (temp > callAmount)
                                        {
                                            waiting = Enumerable.Range(0, playerAmount).Count(i => i != cP && CanAct(players, i));
                                        }
                                        break;
                                    case "CALL":
                                        temp = Math.Min(callAmount, players[cP, 0]); //All in if you can't afford it
                                        players[cP, 0] -= temp;
                                        bets[cP] += temp;
                                        pool += temp;
                                        break;
                                    case "CHCK":
                                        if (callAmount > 0)
                                        {
                                            players[cP, 1] = 0;
                                        }
                                        break;
                                    default: //FOLD, or the player disconnected
                                        players[cP, 1] = 0;
                                        break;
                                }
                            }
                        }

                        //Check for who won, and pay out. Players who are all in can only win as much from each player as they put in themselves
                        int[] handRatings = new int[playerAmount];
                        for(int i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] != 4)
                            {
                                continue;
                            }
                            handRatings[i] = Game.BestHand(HandfromArray(hands, i), plank);
                        }
                        Int32[] levels = Enumerable.Range(0, playerAmount).Where(i => players[i, 1] == 4).Select(i => bets[i]).Distinct().OrderBy(b => b).ToArray();
                        Int32 paid = 0;
                        foreach (Int32 level in levels)
                        {
                            //The last pot also takes anything folded players put in above it
                            Int32 upTo = level == levels.Last() ? Int32.MaxValue : level;
                            Int32 pot = bets.Sum(b => Math.Min(b, upTo) - Math.Min(b, paid));
                            Int32[] eligible = Enumerable.Range(0, playerAmount).Where(i => players[i, 1] == 4 && bets[i] >= level).ToArray();
                            Int32 best = eligible.Max(i => handRatings[i]);
                            Int32[] winners = eligible.Where(i => handRatings[i] == best).ToArray();
                            //If only one player put money in this pot, they are just getting it back
                            bool refund = bets.Count(b => b > paid) == 1;
                            for (Int32 w = 0; w < winners.Length; w++)
                            {
                                Int32 share = pot / winners.Length + (w < pot % winners.Length ? 1 : 0);
                                players[winners[w], 0] += share; //Big money, ayyy
                                if (!refund)
                                {
                                    server.sendStringToAll("WINR");
                                    server.sendIntToAll(winners[w]);
                                    server.sendIntToAll(share);
                                    Console.WriteLine("Player " + (winners[w] + 1).ToString() + " wins " + share.ToString());
                                }
                            }
                            paid = level;
                        }

                        //Check for bankruptcy
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] != 3 && (players[i, 0] < 100 || !server.isConnected(i)))
                            {
                                players[i, 1] = 3; //RIP
                                server.sendString("KILL", i);
                                server.drop(i);
                            }
                        }

                        //The game is over when there is only one left
                        if (Enumerable.Range(0, playerAmount).Count(i => players[i, 1] != 3) < 2)
                        {
                            server.sendStringToAll("KILL");
                            running = false;
                        }
                    }
                    Console.WriteLine("Game over. Press ENTER to close.");
                    Console.ReadLine();
                    break;
            }
        }
    }
    
    public static class Game
    {
        public static IPAddress getLocalIP()
        {
            IPAddress ip;
            foreach (IPAddress i in Dns.GetHostAddresses(""))
            {
                if (i.AddressFamily == AddressFamily.InterNetwork)
                {
                    ip = i;
                    return ip;
                }
            }
            return null;
        }
        static Boolean isFlush(Card[] cards)
        {
            int[] suits = new int[cards.Length];
            int count = 0;
            foreach(var element in cards) //splits the suits from data type Card[]
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                suits[count] = tempInts[1];
                count++; 
            }
            
            var groups = suits.GroupBy(item => item);
            foreach (var group in groups)
            {
                if (group.Count() == 5) //if there are five of the same suit, you have a flush
                {
                    return true;

                }
            }
            return false;
        }

        static Boolean isStraight(Card[] cards)
        {
            int[] ranks = new int[cards.Length];
            int count = 0;
            foreach (var element in cards)//splits the ranks from data type Card[]
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                ranks[count] = tempInts[0];
                count++;
            }
            int[] different = ranks.Distinct().OrderBy(r => r).ToArray();
            if (different.Length < 5) { return false; } //if you don't have 5 different cards
            if (different.SequenceEqual(new[] { 1, 10, 11, 12, 13 })) { return true; } //ace high
            return different[4] - different[0] == 4;
        }
        
        static Boolean isStraightFlush(Card[] cards)
        {
            if(isStraight(cards) && isFlush(cards)) { return true; } // if it's a straight and a flush, it's a straight flush
            else { return false; }
        }

        static Boolean isRoyalFlush(Card[] cards)
        {
            if(isStraightFlush(cards)) //checks if it's a straight flush
            {
                int[] ranks = new int[cards.Length];
                int count = 0;
                foreach (var element in cards)
                {
                    string tempCard = element.ToString();
                    string[] tempStrings = tempCard.Split(',');
                    int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                    ranks[count] = tempInts[0];
                    count++;
                }
                Array.Sort(ranks);
                Int32[] tempHand1 = new Int32[cards.Length];
                Int32 count0 = 0;
                var groups = ranks.GroupBy(item => item);
                if (ranks.Max() == 13 && ranks.Min() == 1) //checks if the lowest card is an ace, and the highest a king
                {
                    foreach (var group in groups)
                    {
                        tempHand1[count0] = group.Key;
                        count0++;
                    }
                    Array.Sort(tempHand1);//checks if you have the cards for a royal flush
                    if (tempHand1[groups.Count() - 1] == 13 && tempHand1[groups.Count() - 2] == 12 && tempHand1[groups.Count() - 3] == 11 && tempHand1[groups.Count() - 4] == 10)
                    {
                        return true;
                    }

                    else { return false; }
                }
                else { return false; }
            }
            else { return false; }
        }

        static Boolean isFullHouse(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            int key = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }

            var groups = rank.GroupBy(item => item);
            foreach (var group in groups) //do you have three of one card
            {
                if (group.Count() >=3)
                {
                    key = group.Key;
                    break;
                }
            }
            foreach (var group in groups) // do you have two of one card, that isn't the one you had three of?
            {
                if (group.Count() >= 2 && group.Key != key && key != 0)
                {
                    return true;
                }
            }
            return false;
        }

        static Boolean isFourOfAKind(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }

            var groups = rank.GroupBy(item => item);
            foreach (var group in groups)
            {
                if (group.Count() >= 4)
                {
                    return true;
                }
            }
            return false;
        }

        static Boolean isThreeOfAKind(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }

            var groups = rank.GroupBy(item => item);
            foreach (var group in groups) // do you have three cards with the same rank
            {
                if (group.Count() >= 3)
                {
                    return true;
                }
            }
            return false;
        }

        static Boolean isTwoPair(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            int key = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }

            var groups = rank.GroupBy(item => item); // do you have two of the same card
            foreach (var group in groups)
            {
                if (group.Count() >= 2)
                {
                    key = group.Key;
                    break;
                }
            }
            foreach (var group in groups)// do you have two of the same card, that isn't the same type of cards as the one you just had
            {
                if (group.Count() >= 2 && group.Key != key && key != 0)
                {
                    return true;
                }
            }
            return false;
        }

        static Boolean isPair(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }

            var groups = rank.GroupBy(item => item); // do you have two cards of the same value
            foreach (var group in groups)
            {
                if (group.Count() >= 2)
                {
                    return true;
                }
            }
            return false;
        }

        //Orders the ranks of a five card hand, to decide between two hands of the same kind
        static int tieBreaker(Card[] cards)
        {
            int[] rank = new int[cards.Length];
            int count = 0;
            foreach (var element in cards)
            {
                string tempCard = element.ToString();
                string[] tempStrings = tempCard.Split(',');
                int[] tempInts = Array.ConvertAll(tempStrings, s => int.Parse(s));
                rank[count] = tempInts[0];
                count++;
            }
            //The ace is high (14), except in the straight A-2-3-4-5
            if (!(isStraight(cards) && rank.Contains(2)))
            {
                rank = rank.Select(r => r == 1 ? 14 : r).ToArray();
            }
            //Biggest groups first, then the highest rank
            return rank.GroupBy(item => item)
                .OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key)
                .SelectMany(g => g)
                .Aggregate(0, (total, r) => total * 15 + r);
        }

        static int deckValue(Card[] cards)
        {
            const int step = 1000000; //bigger than any tieBreaker
            int ties = tieBreaker(cards);
            if (isRoyalFlush(cards)) { return 9 * step + ties; }
            if (isStraightFlush(cards)) { return 8 * step + ties; }
            if (isFourOfAKind(cards)) { return 7 * step + ties; }
            if (isFullHouse(cards)) { return 6 * step + ties; }
            if (isFlush(cards)) { return 5 * step + ties; }
            if (isStraight(cards)) { return 4 * step + ties; }
            if (isThreeOfAKind(cards)) { return 3 * step + ties; }
            if (isTwoPair(cards)) { return 2 * step + ties; }
            if (isPair(cards)) { return step + ties; }
            else {return ties; }
        }

        //The value of the best five cards out of your two and the five on the board
        public static int BestHand(Card[] playerHand, Card[] board)
        {
            Card[] cards = playerHand.Concat(board).ToArray();
            int best = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                for (int j = i + 1; j < cards.Length; j++)
                {
                    //leave out card i and j
                    Card[] five = cards.Where((card, k) => k != i && k != j).ToArray();
                    best = Math.Max(best, deckValue(five));
                }
            }
            return best;
        }
    }

    public class Server
    {
        System.Text.ASCIIEncoding encoder = new System.Text.ASCIIEncoding();
        public Socket[] sockets = new Socket[16];
        public Int32 players = 0;
        Socket s;

        public Server(IPAddress ip, Int32 port = 31415)
        {
            s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            IPEndPoint endpoint = new IPEndPoint(ip, port);
            try
            {
                s.Bind(endpoint);
            }
            catch (SocketException)
            {
                Console.WriteLine("The IP you inserted is invalid. The program will now exit..");
                Console.ReadKey();
                System.Environment.Exit(1);
            }
        }

        StreamReader[] readers = new StreamReader[16];

        public void acceptPlayer(Int32 slot)
        {
            sockets[slot] = s.Accept();
            readers[slot] = new StreamReader(new NetworkStream(sockets[slot]), encoder);
            players++;
        }

        public bool isConnected(Int32 slot)
        {
            return sockets[slot] != null;
        }

        public void drop(Int32 slot)
        {
            if (sockets[slot] != null)
            {
                sockets[slot].Close();
                sockets[slot] = null;
            }
        }

        public void listen(int queue = 10)
        {
            s.Listen(queue);
        }

        public void sendString(string message, Int32 slot)
        {
            if (sockets[slot] == null) { return; }
            try
            {
                sockets[slot].Send(encoder.GetBytes(message + "\n"));
            }
            catch (SocketException)
            {
                drop(slot);
            }
        }

        public void sendCard(Card message, Int32 slot)
        {
            sendString(message.ToString(), slot);
        }

        public void sendStringToAll(string message)
        {
            for (Int32 i = 0; i < players; i++)
            {
                sendString(message, i);
            }
        }

        public void sendIntToAll(Int32 message)
        {
            for (Int32 i = 0; i < players; i++)
            {
                sendInt(message, i);
            }
        }

        public void sendInt(Int32 message, Int32 slot)
        {
            sendString(message.ToString(), slot);
        }

        public Int32 receiveInt(Int32 slot)
        {
            Int32 number;
            Int32.TryParse(receiveString(slot), out number);
            return number;
        }

        //Returns "" if the player has disconnected
        public string receiveString(Int32 slot)
        {
            if (sockets[slot] == null) { return ""; }
            string line = null;
            try
            {
                line = readers[slot].ReadLine();
            }
            catch (IOException) { }
            if (line == null)
            {
                drop(slot);
                return "";
            }
            return line;
        }
    }

    public class Client
    {
        System.Text.ASCIIEncoding encoder = new System.Text.ASCIIEncoding();
        Socket s;
        StreamReader reader;

        public Client()
        {
            s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        }

        public void connect(IPAddress ip, Int32 port = 31415)
        {
            s.Connect(ip, port);
            reader = new StreamReader(new NetworkStream(s), encoder);
        }

        public void sendString(string message)
        {
            s.Send(encoder.GetBytes(message + "\n"));
        }

        public void sendInt(Int32 message)
        {
            sendString(message.ToString());
        }

        public Int32 receiveInt()
        {
            return Convert.ToInt32(receiveString());
        }

        public string receiveString()
        {
            string line = reader.ReadLine();
            if (line == null)
            {
                Console.WriteLine("Lost connection to the host.");
                Environment.Exit(1);
            }
            return line;
        }

        public Card receiveCard()
        {
            string recievedCardString = receiveString();
            string[] recievedCardStringArray = recievedCardString.Split(',');
            Int32[] recievedCardInts = Array.ConvertAll(recievedCardStringArray, int.Parse);

            Card recievedCard = new Card(recievedCardInts[0], recievedCardInts[1]);
            return recievedCard;
        }
    }
}
