using System;
using System.Collections.Generic;
using System.Text;
using System.Net;
using System.Net.Sockets;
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
            Console.Write(tempBoard[amount-1].ToString());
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
                    connection.receiveString(5);
                    Console.Clear();
                    ////////////////////
                    /// GAME RUNNING ///
                    ////////////////////

                    Int32 playerCount = connection.receiveInt();
                    Console.WriteLine(playerCount.ToString() + " players");
                    Int32 bet = 0;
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
                        tempString = connection.receiveString(4);
                        if (tempString == "TURN")
                        {
                            //Options need to be implemented in the display
                            //1 = check, 2= call, 3= raise, 4= fold
                            Console.WriteLine("Input number: 1 = Check, 2= Call, 3= Raise, 4 = Fold");
                            picking:
                            string answer = Console.ReadLine();
                            if (answer.Length == 1)
                            {
                                try
                                {
                                    Convert.ToInt32(answer);
                                }
                                catch (FormatException)
                                {
                                    Console.WriteLine("Invalid input");
                                    goto picking;
                                }
                            }
                            else
                            {
                                Console.WriteLine("Invalid input");
                                goto picking;
                            }

                            switch (answer)
                            {
                                case "1":
                                    if (bet == currentBet)
                                    {
                                        connection.sendString("CHCK");
                                    }
                                    else
                                    {
                                        goto picking;
                                    }
                                    break;
                                case "2":
                                    connection.sendString("CALL");
                                    connection.sendInt(Math.Min(currentBet - bet, money)); //the server waits for the amount
                                    bet = currentBet;
                                    break;
                                case "3":
                                    if (money < currentBet-bet + 1)
                                    {
                                        Console.WriteLine("You don't have enough money left for that, pick your option again.");
                                        goto picking;
                                    }
                                    Console.WriteLine("Amount (minimum " + currentBet.ToString() + "): ");
                                    Int32 raise;
                                    Int32.TryParse(Console.ReadLine(), out raise);
                                    if (raise+bet > currentBet && raise <= money)
                                    {
                                        connection.sendString("RAIS");
                                        connection.sendInt(raise);
                                        bet += raise;
                                    }
                                    else
                                    {
                                        Console.WriteLine("Not high enough, pick your option again.");
                                        goto picking;
                                    }
                                    break;
                                case "4":
                                    connection.sendString("FOLD");
                                    break;
                                default:
                                    goto picking;
                            }
                        }
                        else if (tempString == "SMLL")
                        {
                            bet = 100;
                        }
                        else if (tempString == "BIGB")
                        {
                            bet = 200;
                        }
                        else if (tempString == "KILL" || tempString == "") //"" = host is gone
                        {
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
                            Console.WriteLine("Pool: " + currentBet);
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
                            Print("Cardsdisplayed: " + cardsDisplayed.ToString());
                            PrintHand(hand);
                            if(cardsDisplayed > 2) { printBoard(board, cardsDisplayed); }
                            Print("Printed board");
                            for (Int32 i = 0; i < playerCount; i++)
                            {
                                displayedPlayers[i] = "Player " + (playerList[i, 2] + 1).ToString() + ": Money - " + playerList[i, 3].ToString();
                                if (playerList[i, 1] != 4)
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
                            bet = 0;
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
                            Console.Clear();
                            Console.WriteLine("Player " + connection.receiveInt().ToString() + " has won, and takes " + connection.receiveInt().ToString());
                        }
                    }

                    break;
                case "2": //HOST
                    Int32 playerAmount;
                    Int32 initialMoney;
                    Int32 dead = 0;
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
                    Int32[,] players = new Int32[playerAmount+1,3];
                    for (Int32 i = 0; i < playerAmount; i++)
                    {
                        players[i,0] = initialMoney;

                        //Flag for status checks, big blind, small blind and bankruptcy
                        //0 = nothing, 1 = small blind, 2 = big blind, 3 = shit  creek without a paddle, 4 = in-round
                        players[i, 1] = 0;
                    }

                    //Initial big/small blind
                    players[0, 1] = 1;
                    players[1, 1] = 2;

                    //Ghost player to make handling of players easier later on, sits outside the visible range of for loops, because they run towards the playerAmount
                    players[playerAmount, 0] = 0;
                    players[playerAmount, 1] = 3;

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
                    Int32 small = -1;
                    while (running)
                    {
                        mainDeck.Shuffle();
                        Card[,] hands = mainDeck.PlayerHands(playerAmount);
                        //Plank is board, know your synonyms
                        Card[] plank = mainDeck.BuildBoard();

                        //Kills bankrupt players
                        for (Int32 i = playerAmount - 1; i >= 0; i--)
                        {
                            if (players[i, 1] != 3) continue;
                            for (Int32 j = i; j < playerAmount; j++)
                            {
                                players[j, 0] = players[j + 1, 0];
                                players[j, 1] = players[j + 1, 1];
                                players[j, 2] = players[j + 1, 2];
                            }
                            if (i <= small) small--; //so the blinds don't skip anyone
                        }

                        //Reduce playerAmount by amount of players that got killed
                        playerAmount -= dead;
                        dead = 0;

                        //Game over when only one is left
                        if (playerAmount < 2)
                        {
                            server.sendString("KILL", players[0, 2]);
                            break;
                        }

                        //Send hands to all players
                        server.sendStringToAll("HAND");
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            for (int j = 0; j < 2; j++)
                            {
                                server.sendCard(hands[i, j], players[i, 2]);
                            }
                        }

                        //Send board to players
                        server.sendStringToAll("BORD");
                        for(int i = 0; i < playerAmount; i++)
                        {
                            for (int j = 0; j < 5; j++)
                            {
                                server.sendCard(plank[j], players[i, 2]);
                            }
                        }
                        
                        //Assigns big and small blinds
                        small = (small + 1) % playerAmount;
                        Int32 big = (small + 1) % playerAmount;
                        players[small, 1] = 1;
                        players[big, 1] = 2;
                        server.sendString("SMLL", players[small, 2]);
                        server.sendString("BIGB", players[big, 2]);

                        /////////////////////////
                        /// ROUNDS BEGIN HERE ///
                        /////////////////////////

                        bets = new Int32[playerAmount];
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            bets[i] = 0;
                        }

                        //Big blind and small blind
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] == 1)
                            {
                                bets[i] = Math.Min(100, players[i, 0]);
                                players[i, 0] -= bets[i];
                            }
                            if (players[i, 1] == 2)
                            {
                                bets[i] = Math.Min(200, players[i, 0]);
                                players[i, 0] -= bets[i];
                            }
                        }

                        pool = bets.Sum();

                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            players[i, 1] = 4;
                        }

                        round = 1;
                        while (round < 5)
                        {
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
                        Console.WriteLine(round);

                            Int32 first = (round == 1 ? small + 2 : small) % playerAmount;
                            for (Int32 cP = first, waiting = playerAmount; waiting > 0; cP = (cP + 1) % playerAmount, waiting--)
                            {
                                //Skip players who folded or are all in, and stop asking when only one is left
                                if (players[cP, 1] != 4 || players[cP, 0] == 0 || Enumerable.Range(0, playerAmount).Count(i => players[i, 1] == 4) < 2) continue;

                                server.sendString("TURN", players[cP, 2]);

                                //Tager imod input fra spillere, går ud fra at clients'ne ved hvad de laver så serveren ikke behøver at sende beskeder frem og tilbage indtil den får et gyldigt svar
                                string answer = server.receiveString(players[cP, 2], 4);
                                Int32 temp;
                                switch (answer)
                                {
                                    case "FOLD":
                                    default: //also if they disconnected
                                        players[cP, 1] = 0;
                                        bets[cP] = 0;
                                        break;
                                    case "RAIS":
                                        temp = server.receiveInt(players[cP, 2]);
                                        players[cP, 0] -= temp;
                                        bets[cP] += temp;
                                        pool += temp;
                                        waiting = playerAmount; //everyone else has to answer
                                        break;
                                    case "CALL":
                                        temp = server.receiveInt(players[cP, 2]);
                                        players[cP, 0] -= temp;
                                        bets[cP] += temp;
                                        pool += temp;
                                        break;
                                    case "CHCK":
                                        break;
                                }


                                //Update board for everyone here.
                                server.sendStringToAll("PING");
                                //Player count
                                server.sendIntToAll(playerAmount);
                                //Cash for all players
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
                            }
                            round++;
                        }
                        //Check for who won somewhere in here, and update player on that information
                        int[] handRatings = new int[playerAmount];
                        for(int i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] != 4)
                            {
                                continue;
                            }
                            handRatings[i] = Game.BestHand(HandfromArray(hands, i), plank);
                        }
                        int maxValue = handRatings.Max();
                        for (int i = 0; i < playerAmount; i++)
                        {
                            if (handRatings[i] == maxValue) players[i, 1] = 5; //more than one if it's a tie
                        }
                        int share = pool / handRatings.Count(r => r == maxValue);


                        //Check for bankruptcy and pay winner
                        for (Int32 i = 0; i < playerAmount; i++)
                        {
                            if (players[i, 1] == 5)
                            {
                                players[i, 0] += share; //Big money, ayyy
                                server.sendStringToAll("WINR");
                                server.sendIntToAll(players[i, 2] + 1);
                                server.sendIntToAll(share);
                            }
                            if (players[i, 0] < 100)
                            {
                                players[i, 1] = 3; //RIP
                                server.sendString("KILL", players[i, 2]);
                                dead += 1;
                            }
                            else
                            {
                                players[i, 1] = 0;
                            }
                        }
                    }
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
        //Reads one message, so they can't run together
        public static string ReadLine(Socket s)
        {
            string line = "";
            byte[] b = new byte[1];
            try
            {
                while (s.Receive(b) == 1 && b[0] != '\n') line += (char)b[0];
            }
            catch (SocketException) { }
            return line;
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
            Array.Sort(ranks);
            Int32[] tempHand1 = new Int32[ranks.Distinct().Count()];
            Int32[] tempHand = new Int32[ranks.Distinct().Count()];
            Int32[] tempHand0 = new Int32[5];
            Int32 count0 = 0;
            var groups = ranks.GroupBy(item => item);
            if (groups.Count() < 5) { return false; } //if you don't have 5 different cards
            if (ranks.Max() == 13 && ranks.Min() == 1)
            {
                foreach (var group in groups)
                {
                    tempHand1[count0] = group.Key;
                    count0++;
                }
                Array.Sort(tempHand1);
                if(tempHand1[groups.Count()-1] == 13 && tempHand1[groups.Count()-2] == 12 && tempHand1[groups.Count()-3] == 11 && tempHand1[groups.Count()-4] == 10)
                {
                    return true;
                }
                    
                count0 = 0;
            }
            if (groups.Count() == 5) //if you have 5 different cards
            {
                foreach (var group in groups)
                {
                    tempHand[count0++] = group.Key;
                }
                Array.Sort(tempHand);
                if (tempHand[4] - tempHand[0] == 4) { return true; }
                return false;
            }
            if (groups.Count() == 6) // if you have 6 different cards
            {
                foreach (var group in groups)
                {
                    tempHand[count0++] = group.Key;
                }
                for (int i = 0; i < 2; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        tempHand0[j] = tempHand[j + i];
                    }
                    if (tempHand0[4] - tempHand0[0] == 4) { return true; }

                }
                return false;
            }
            if (groups.Count() == 7)// if you have 7 different cards
            {
                foreach (var group in groups)
                {
                    tempHand[count0++] = group.Key;
                }
                for (int i = 0; i < 3; i++)
                {
                    for (int j = 0; j < 5; j++)
                    {
                        tempHand0[j] = tempHand[j + i];
                    }
                    if (tempHand0[4] - tempHand0[0] == 4) { return true; }
                }
                return false;
            }
            return false;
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
                Int32[] tempHand1 = new Int32[ranks.Distinct().Count()];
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

        static int highCard(Card[] cards)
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
            //Pairs and triples count first, then the highest cards
            return rank.GroupBy(r => r).OrderByDescending(g => g.Count()).ThenByDescending(g => g.Key)
                .SelectMany(g => g).Aggregate(0, (total, r) => total * 15 + r);
        }

        static int deckValue(Card[] cards)
        {
            int highValue = 0; //BestHand adds highCard
            if (isRoyalFlush(cards)) { return 180 + highValue; }
            if (isStraightFlush(cards)) { return 160 + highValue; }
            if (isFourOfAKind(cards)) { return 140 + highValue; }
            if (isFullHouse(cards)) { return 120 + highValue; }
            if (isFlush(cards)) { return 100 + highValue; }
            if (isStraight(cards)) { return 80 + highValue; }
            if (isThreeOfAKind(cards)) { return 60 + highValue; }
            if (isTwoPair(cards)) { return 40 + highValue; }
            if (isPair(cards)) { return 20 + highValue; }
            else {return highValue; }







        }

        public static int BestHand(Card[] playerHand, Card[] board)
        {
            int cardAmount = playerHand.Length + board.Length;
            Card[] cards = new Card[cardAmount];
            for (int i = 0; i < cardAmount; i++)
            {
                if (i < playerHand.Length) { cards[i] = playerHand[i]; }
                else { cards[i] = board[i - playerHand.Length]; }
            }
            //Try every five of the seven cards
            int best = 0;
            for (int i = 0; i < cardAmount; i++)
            {
                for (int j = i + 1; j < cardAmount; j++)
                {
                    Card[] five = cards.Where((c, k) => k != i && k != j).ToArray();
                    best = Math.Max(best, deckValue(five) * 1000000 + highCard(five));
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

        public void acceptPlayer(Int32 slot)
        {
            sockets[slot] = s.Accept();
            players++;
        }

        public void listen(int queue = 10)
        {
            s.Listen(queue);
        }

        public void sendString(string message, Int32 slot)
        {
            try { sockets[slot].Send(encoder.GetBytes(message + "\n")); }
            catch (SocketException) { } //they've left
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
            return Convert.ToInt32(Game.ReadLine(sockets[slot]));
        }

        public string receiveString(Int32 slot, Int32 length = 32)
        {
            return Game.ReadLine(sockets[slot]);
        }
    }

    public class Client
    {
        System.Text.ASCIIEncoding encoder = new System.Text.ASCIIEncoding();
        Socket s;

        public Client()
        {
            s = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
        }

        public void connect(IPAddress ip, Int32 port = 31415)
        {
            s.Connect(ip, port);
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
            return Convert.ToInt32(Game.ReadLine(s));
        }

        public string receiveString(Int32 length = 32)
        {
            return Game.ReadLine(s);
        }

        public Card receiveCard(Int32 length = 32)
        {
            string recievedCardString = Game.ReadLine(s);
            string[] recievedCardStringArray = recievedCardString.Split(',');
            Int32[] recievedCardInts = Array.ConvertAll(recievedCardStringArray, int.Parse);

            Card recievedCard = new Card(recievedCardInts[0], recievedCardInts[1]);
            return recievedCard;
        }
    }
}