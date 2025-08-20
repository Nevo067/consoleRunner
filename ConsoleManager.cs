using System;
using System.Collections.Generic;
using System.Linq;

public class ConsoleManager
{
    private Board board;
    private BoardPlayer currentPlayer;
    private BoardPlayer opponentPlayer;
    private bool isRunning = true;
    
    // IA Controller
    private AIPlayerController aiController;
    private bool isAITurn = false;
    private const int HUMAN_PLAYER_INDEX = 0;
    private const int AI_PLAYER_INDEX = 1;
    
    // Dernière action effectuée pour les réponses
    private string lastActionDescription = "";
    private string lastActionPlayer = "";

    public void Start()
    {
        Console.WriteLine("Bienvenue dans le jeu de cartes en console !");
        
        RegisterGameElements();
        
        board = new Board();
        board.PhaseModelManager = new PhaseModelManager();

        board.PhaseModelManager.OnPhaseStart += HandlePhaseStart;
        board.PhaseModelManager.OnPhaseChange += HandlePhaseChange;

        currentPlayer = board.GetPlayer(HUMAN_PLAYER_INDEX);
        opponentPlayer = board.GetPlayer(AI_PLAYER_INDEX);
        
        // Initialiser l'IA
        var gameManager = new GameManager();
        gameManager.players = new List<BoardPlayer> { currentPlayer, opponentPlayer };
        aiController = new AIPlayerController(gameManager, AI_PLAYER_INDEX);
        
        CardFactory.CreateRandomDeckFromCardNames((DeckZone)currentPlayer.deckZone, 20);
        CardFactory.CreateRandomDeckFromCardNames((DeckZone)opponentPlayer.deckZone, 20);

        for (int i = 0; i < 5; i++)
        {
            currentPlayer.DrawCard();
            opponentPlayer.DrawCard();
        }
        
        board.PhaseModelManager.InitPhase();

        GameLoop();
    }

    private void GameLoop()
    {
        while(isRunning)
        {
            // Vérifier si c'est le tour de l'IA
            CheckAITurn();
            
            if (isAITurn)
            {
                // L'IA joue une seule action à la fois
                Console.WriteLine("\n=== TOUR DE L'IA ===");
                ExecuteSingleAIAction();
                
                // Après chaque action de l'IA, permettre au joueur de répondre
                Console.WriteLine("🎯 Vous pouvez maintenant répondre à l'action de l'IA !");
                GiveOpponentResponseOpportunity();
                
                // Continuer le tour de l'IA ou passer au joueur humain
                if (ShouldContinueAITurn())
                {
                    Console.WriteLine("🤖 L'IA continue son tour...");
                    Console.WriteLine("Appuyez sur une touche pour continuer...");
                    Console.ReadKey();
                }
                else
                {
                    Console.WriteLine("✅ Tour de l'IA terminé, passage au joueur humain.");
                    SwitchTurn();
                }
            }
            else
            {
                // Tour du joueur humain - interface normale
                Console.Write("> ");
                string command = Console.ReadLine();
                if (!string.IsNullOrEmpty(command))
                {
                    ProcessCommand(command);
                }
            }
        }
    }

    void HandlePhaseStart(Phase newPhase)
    {
        if (newPhase == Phase.Draw)
        {
            SwitchTurn();
            currentPlayer.DrawCard();
            Console.WriteLine($"{GetCurrentPlayerName()} a pioché une carte.");
        }
        
        if (newPhase == Phase.End)
        {
            currentPlayer.ResetMonstersTurn();
        }

        ShowGameState();
    }

    void HandlePhaseChange(Phase oldPhase, Phase newPhase)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine($"--- Changement de phase : {oldPhase} -> {newPhase} ---");
        Console.ResetColor();
    }


    void RegisterGameElements()
    {
        if (!CardFactory.IsCardTypeRegistered("Dragon Blanc"))
            CardFactory.RegisterCard("Dragon Blanc", (name, description) => new MonsterCard(name, description, MonsterTypeConverterEnum.Normal, ElementTypeEnum.Fire) { AttackPoints = 3000, DefensePoints = 2500 });
        if (!CardFactory.IsCardTypeRegistered("Magicien Sombre"))
            CardFactory.RegisterCard("Magicien Sombre", (name, description) => new MonsterCard(name, description, MonsterTypeConverterEnum.Effect, ElementTypeEnum.Water) { AttackPoints = 2500, DefensePoints = 2100 });
        if (!CardFactory.IsCardTypeRegistered("Gobelin Féroce"))
            CardFactory.RegisterCard("Gobelin Féroce", (name, description) => new MonsterCard(name, description, MonsterTypeConverterEnum.Normal, ElementTypeEnum.Earth) { AttackPoints = 1200, DefensePoints = 800 });
        
        // Cartes avec effets
        if (!CardFactory.IsCardTypeRegistered("Pot de Cupidité"))
            CardFactory.RegisterCard("Pot de Cupidité", (name, description) => CreatePotOfGreed(name, description));
        if (!CardFactory.IsCardTypeRegistered("Guérison Mystique"))
            CardFactory.RegisterCard("Guérison Mystique", (name, description) => CreateMysticalHeal(name, description));
        if (!CardFactory.IsCardTypeRegistered("Négation Magique"))
            CardFactory.RegisterCard("Négation Magique", (name, description) => CreateCounterSpell(name, description));
    }

    SpellCard CreatePotOfGreed(string name, string description)
    {
        var card = new SpellCard(name, "Piochez 2 cartes.");
        var effect = new TestEffect("Pot de Cupidité");
        effect.Commands.Add(new DrawCardCommand(currentPlayer, 2));
        card.Effects.Add(effect);
        return card;
    }

    SpellCard CreateMysticalHeal(string name, string description)
    {
        var card = new SpellCard(name, "Gagnez 1000 Points de Vie.");
        var effect = new TestEffect("Guérison");
        effect.Commands.Add(new GainLpCommand(currentPlayer, 1000));
        card.Effects.Add(effect);
        return card;
    }

    SpellCard CreateCounterSpell(string name, string description)
    {
        var card = new SpellCard(name, "Annule le dernier effet activé.");
        var counterEffect = new CounterEffect("Négation", CounterEffect.CounterType.LastEffect);
        card.Effects.Add(counterEffect);
        return card;
    }

    void ProcessCommand(string command)
    {
        string[] parts = command.Split(' ');
        string commandName = parts[0];

        switch (commandName)
        {
            case "next":
                board.PhaseModelManager.NextPhase();
                break;
            case "play":
                if (board.PhaseModelManager.GetCurrentPhase() != Phase.Main)
                {
                    Console.WriteLine("Vous ne pouvez jouer des cartes qu'en Main Phase.");
                    return;
                }
                if (parts.Length > 2 && int.TryParse(parts[1], out int handIndex) && int.TryParse(parts[2], out int boardIndex))
                {
                    PlayCard(handIndex, boardIndex);
                }
                else
                {
                    Console.WriteLine("Syntaxe: play [index_main] [index_plateau]");
                }
                break;
            case "attack":
                 if (board.PhaseModelManager.GetCurrentPhase() != Phase.Battle)
                {
                    Console.WriteLine("Vous ne pouvez attaquer qu'en Battle Phase.");
                    return;
                }
                if (parts.Length > 2 && int.TryParse(parts[1], out int attackerIndex) && int.TryParse(parts[2], out int defenderIndex))
                {
                    Attack(attackerIndex, defenderIndex);
                }
                else
                {
                    Console.WriteLine("Syntaxe: attack [votre_monstre_idx] [monstre_adverse_idx]");
                }
                break;
            case "effect":
                if (parts.Length > 2 && int.TryParse(parts[1], out int cardIndex) && int.TryParse(parts[2], out int effectIndex))
                {
                    ActivateEffect(cardIndex, effectIndex);
                }
                else
                {
                    Console.WriteLine("Syntaxe: effect [index_carte] [index_effet]");
                }
                break;
            case "resolve":
                ResolveEffectStack();
                break;
            case "counter":
                if (parts.Length > 1 && parts[1] == "last")
                {
                    CounterLastEffect();
                }
                else if (parts.Length > 2 && int.TryParse(parts[1], out int counterCardIndex) && int.TryParse(parts[2], out int counterEffectIndex))
                {
                    ActivateCounterEffect(counterCardIndex, counterEffectIndex);
                }
                else
                {
                    Console.WriteLine("Syntaxe: counter last OU counter [index_carte] [index_effet]");
                }
                break;
            case "stack":
                ShowEffectStack();
                break;
            case "show":
                if (parts.Length > 1)
                {
                    if (parts[1] == "hand") ShowHand();
                    else if (parts[1] == "board") ShowBoard();
                    else if (parts[1] == "effects" && parts.Length > 2 && int.TryParse(parts[2], out int cardIdx))
                        ShowCardEffects(cardIdx);
                }
                break;
            case "exit":
                isRunning = false;
                break;
            default:
                Console.WriteLine("Commande non reconnue.");
                break;
        }
    }

    void PlayCard(int handIndex, int boardIndex)
    {
        if (handIndex < 0 || handIndex >= currentPlayer.handZone.GetCardCount())
        {
            Console.WriteLine("Index de carte en main invalide.");
            return;
        }

        CardModel cardToPlay = currentPlayer.handZone.GetCard(handIndex);
        
        if (cardToPlay is MonsterCard monsterCard)
        {
            if (board.NormalPlaceMonsterCard(GetCurrentPlayerIndex(), boardIndex, monsterCard))
            {
                currentPlayer.handZone.RemoveCard(cardToPlay);
                Console.WriteLine($"{GetCurrentPlayerName()} a joué {cardToPlay.Name}.");
                
                // Enregistrer l'action pour les réponses
                lastActionDescription = $"Jouer le monstre {cardToPlay.Name} (ATK: {cardToPlay.AttackPoints} / DEF: {cardToPlay.DefensePoints})";
                lastActionPlayer = GetCurrentPlayerName();
                
                // Donner la possibilité de répondre avec des effets
                Console.WriteLine("🎯 L'adversaire peut maintenant répondre avec des effets !");
                GiveOpponentResponseOpportunity();
                
                ShowGameState();
            }
            else
            {
                 Console.WriteLine("Impossible de jouer cette carte monstre maintenant.");
            }
        }
        else
        {
            Console.WriteLine("Seules les cartes monstres peuvent être jouées pour le moment.");
        }
    }

    void Attack(int attackerIndex, int defenderIndex)
    {
        MonsterCard attacker = currentPlayer.monsterZone.GetCard(attackerIndex) as MonsterCard;
        MonsterCard defender = opponentPlayer.monsterZone.GetCard(defenderIndex) as MonsterCard;

        if (attacker == null)
        {
            Console.WriteLine($"Il n'y a pas de monstre à l'index {attackerIndex} pour {GetCurrentPlayerName()}.");
            return;
        }
        if (defender == null)
        {
            Console.WriteLine($"Il n'y a pas de monstre à l'index {defenderIndex} pour l'adversaire.");
            return;
        }
        
        CardContext context = new CardContext
        {
            SourcePlayer = currentPlayer,
            TargetPlayer = opponentPlayer,
            SourceCard = attacker,
            TargetCard = defender
        };

        // Exécuter le combat avec notre nouvelle méthode
        ExecuteMonsterCombat(attacker, defender, context);
        
        // Enregistrer l'action pour les réponses
        lastActionDescription = $"Attaquer avec {attacker.Name} (ATK: {attacker.AttackPoints}) VS {defender.Name} (DEF: {defender.DefensePoints})";
        lastActionPlayer = GetCurrentPlayerName();
        
        // Donner la possibilité de répondre avec des effets
        Console.WriteLine("🎯 L'adversaire peut maintenant répondre avec des effets !");
        GiveOpponentResponseOpportunity();
        
        ShowGameState();
    }

    void ActivateEffect(int handIndex, int effectIndex)
    {
        if (handIndex < 0 || handIndex >= currentPlayer.handZone.GetCardCount())
        {
            Console.WriteLine("Index de carte en main invalide.");
            return;
        }

        CardModel card = currentPlayer.handZone.GetCard(handIndex);
        if (card.Effects.Count == 0)
        {
            Console.WriteLine($"{card.Name} n'a aucun effet.");
            return;
        }

        if (effectIndex < 0 || effectIndex >= card.Effects.Count)
        {
            Console.WriteLine("Index d'effet invalide.");
            return;
        }

        // Créer le contexte
        var context = new CardContext(card, currentPlayer, board.PhaseModelManager);

        // Utiliser le nouveau service qui ajoute à la pile
        string reason;
        bool success = EnhancedEffectService.TryActivateEffectToStack(card, effectIndex, context, out reason);

        if (success)
        {
            Console.WriteLine($"✓ Effet '{card.Effects[effectIndex].Name}' ajouté à la pile d'effets !");
            Console.WriteLine($"Pile d'effets: {EffectStackManager.Instance.MainStack.PendingCount} effet(s) en attente");
            
            // Enregistrer l'action pour les réponses
            lastActionDescription = $"Activer l'effet '{card.Effects[effectIndex].Name}' de {card.Name}";
            lastActionPlayer = GetCurrentPlayerName();
            
            // Retirer la carte de la main si c'est un sort
            if (card is SpellCard)
            {
                currentPlayer.RemoveCardFromHand(card);
                currentPlayer.SendCardToGrave(card);
                Console.WriteLine($"{card.Name} a été envoyée au cimetière.");
            }
            
            // Donner la possibilité de répondre avec des effets
            Console.WriteLine("🎯 L'adversaire peut maintenant répondre avec des effets !");
            GiveOpponentResponseOpportunity();
            
            ShowEffectStack();
            Console.WriteLine("Utilisez 'resolve' pour résoudre la pile ou 'counter' pour annuler un effet.");
        }
        else
        {
            Console.WriteLine($"✗ Impossible d'activer l'effet : {reason}");
        }
    }

    void ShowCardEffects(int handIndex)
    {
        if (handIndex < 0 || handIndex >= currentPlayer.handZone.GetCardCount())
        {
            Console.WriteLine("Index de carte en main invalide.");
            return;
        }

        CardModel card = currentPlayer.handZone.GetCard(handIndex);
        Console.WriteLine($"--- Effets de {card.Name} ---");
        
        if (card.Effects.Count == 0)
        {
            Console.WriteLine("Cette carte n'a aucun effet.");
            return;
        }

        for (int i = 0; i < card.Effects.Count; i++)
        {
            var effect = card.Effects[i];
            var context = new CardContext(card, currentPlayer, board.PhaseModelManager);
            bool canActivate = effect.CanExecute(context);
            string status = canActivate ? "✓ Activable" : "✗ Non activable";
            
            Console.WriteLine($"[{i}] {effect.Name} - {status}");
            Console.WriteLine($"    Description: {effect.Description}");
        }
    }

    void ShowHand()
    {
        Console.WriteLine($"--- Main de {GetCurrentPlayerName()} ---");
        for (int i = 0; i < currentPlayer.handZone.GetCardCount(); i++)
        {
            CardModel card = currentPlayer.handZone.GetCard(i);
            string effectsInfo = card.Effects.Count > 0 ? $" [⚡{card.Effects.Count} effet(s)]" : "";
            string type = card is MonsterCard ? "[MONSTRE]" : "[SORT]";
            Console.WriteLine($"[{i}] {type} {card.Name}{effectsInfo}");
        }
    }

    void ShowBoard()
    {
        Console.WriteLine($"--- Plateau du Joueur Humain ({board.GetPlayer(HUMAN_PLAYER_INDEX).LifePoints} PV) ---");
        foreach(var pair in board.GetPlayer(HUMAN_PLAYER_INDEX).monsterZone.Cards)
        {
            Console.WriteLine($"Slot {pair.Key}: {pair.Value.Name} (ATK: {pair.Value.AttackPoints} / DEF: {pair.Value.DefensePoints})");
        }

        Console.WriteLine($"--- Plateau de l'IA ({board.GetPlayer(AI_PLAYER_INDEX).LifePoints} PV) ---");
        foreach(var pair in board.GetPlayer(AI_PLAYER_INDEX).monsterZone.Cards)
        {
            Console.WriteLine($"Slot {pair.Key}: {pair.Value.Name} (ATK: {pair.Value.AttackPoints} / DEF: {pair.Value.DefensePoints})");
        }
    }

    void ShowGameState()
    {
        Console.WriteLine("=====================================");
        Console.WriteLine($"Phase: {board.PhaseModelManager.GetCurrentPhase()} | Tour de {GetCurrentPlayerName()}");
        ShowBoard();
        ShowAvailableActions();
        Console.WriteLine("=====================================");
    }

    void ShowAvailableActions()
    {
        Console.WriteLine("--- Actions possibles ---");
        var actions = new List<string>();

        switch (board.PhaseModelManager.GetCurrentPhase())
        {
            case Phase.Main:
                if (currentPlayer.handZone.GetCardCount() > 0)
                {
                    actions.Add("play [main_idx] [plateau_idx] - Jouer une carte");
                    actions.Add("effect [carte_idx] [effet_idx] - Activer un effet");
                }
                break;
            case Phase.Battle:
                if (currentPlayer.monsterZone.GetCardCount() > 0)
                    actions.Add("attack [monstre_idx] [cible_idx] - Attaquer");
                break;
        }

        actions.Add("next - Phase suivante");
        actions.Add("resolve - Résoudre la pile d'effets");
        actions.Add("counter last - Annuler le dernier effet");
        actions.Add("counter [carte_idx] [effet_idx] - Activer un effet d'annulation");
        actions.Add("stack - Voir la pile d'effets");
        actions.Add("show hand - Voir votre main");
        actions.Add("show board - Voir le plateau");
        actions.Add("show effects [carte_idx] - Voir les effets d'une carte");
        actions.Add("exit - Quitter");

        foreach(string action in actions) Console.WriteLine(action);
    }
    
    private void CheckAITurn()
    {
        int currentPlayerIndex = GetCurrentPlayerIndex();
        bool shouldBeAITurn = (currentPlayerIndex == AI_PLAYER_INDEX);
        
        // Ne déclencher l'IA que quand ça change vraiment de tour
        if (shouldBeAITurn && !isAITurn)
        {
            isAITurn = true;
        }
        else if (!shouldBeAITurn && isAITurn)
        {
            isAITurn = false;
        }
    }
    
    private void ExecuteSingleAIAction()
    {
        // Vérifier que c'est bien le tour de l'IA
        if (!isAITurn || GetCurrentPlayerIndex() != AI_PLAYER_INDEX)
        {
            Console.WriteLine("[Erreur] Tentative d'exécution IA alors que ce n'est pas son tour");
            return;
        }
        
        try
        {
            // L'IA fait UNE SEULE action selon la phase actuelle
            
            switch (board.PhaseModelManager.GetCurrentPhase())
            {
                case Phase.Draw:
                    Console.WriteLine("[IA] Phase de pioche");
                    // Enregistrer l'action de l'IA pour les réponses
                    lastActionDescription = "Changer de phase : Draw -> Main";
                    lastActionPlayer = "IA";
                    board.PhaseModelManager.NextPhase(); // Aller à Main Phase
                    break;
                    
                case Phase.Main:
                    Console.WriteLine("[IA] Phase principale - L'IA joue une carte");
                    AIPlayMainPhase();
                    break;
                    
                case Phase.Battle:
                    Console.WriteLine("[IA] Phase de combat - L'IA attaque");
                    AIPlayBattlePhase();
                    break;
                    
                case Phase.End:
                    Console.WriteLine("[IA] Fin du tour de l'IA");
                    // Enregistrer l'action de l'IA pour les réponses
                    lastActionDescription = "Fin du tour de l'IA";
                    lastActionPlayer = "IA";
                    board.PhaseModelManager.NextPhase(); // Prochain tour
                    break;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Erreur IA] {ex.Message}");
        }
        
        ShowGameState();
    }
    
    /// <summary>
    /// Détermine si l'IA doit continuer son tour ou passer au joueur humain
    /// </summary>
    private bool ShouldContinueAITurn()
    {
        // L'IA continue si elle n'a pas encore fait toutes ses actions importantes
        var currentPhase = board.PhaseModelManager.GetCurrentPhase();
        
        // Si on est encore en phase Main ou Battle, l'IA peut continuer
        if (currentPhase == Phase.Main || currentPhase == Phase.Battle)
        {
            // Vérifier si l'IA a encore des actions possibles
            if (currentPhase == Phase.Main && HasAIActionsInMainPhase())
                return true;
            if (currentPhase == Phase.Battle && HasAIActionsInBattlePhase())
                return true;
        }
        
        // Sinon, passer au joueur humain
        return false;
    }
    
    /// <summary>
    /// Vérifie si l'IA a encore des actions possibles en phase Main
    /// </summary>
    private bool HasAIActionsInMainPhase()
    {
        // Vérifier si l'IA a des monstres à jouer et des zones libres
        bool hasMonsters = false;
        bool hasEmptySlots = false;
        
        for (int i = 0; i < opponentPlayer.handZone.GetCardCount(); i++)
        {
            if (opponentPlayer.handZone.GetCard(i) is MonsterCard)
            {
                hasMonsters = true;
                break;
            }
        }
        
        for (int i = 0; i < 5; i++)
        {
            if (opponentPlayer.monsterZone.GetCard(i) == null)
            {
                hasEmptySlots = true;
                break;
            }
        }
        
        return hasMonsters && hasEmptySlots;
    }
    
    /// <summary>
    /// Vérifie si l'IA a encore des actions possibles en phase Battle
    /// </summary>
    private bool HasAIActionsInBattlePhase()
    {
        // Vérifier si l'IA a des monstres qui peuvent attaquer
        for (int i = 0; i < 5; i++)
        {
            var monster = opponentPlayer.monsterZone.GetCard(i) as MonsterCard;
            if (monster != null)
            {
                // Pour l'instant, on considère que tous les monstres peuvent attaquer
                // TODO: Implémenter HasAttackedThisTurn dans MonsterCard
                return true;
            }
        }
        return false;
    }
    
    private void AIPlayMainPhase()
    {
        // L'IA joue la carte monstre la plus forte de sa main
        var monsterCardsInHand = new List<(MonsterCard card, int index)>();
        
        for (int i = 0; i < opponentPlayer.handZone.GetCardCount(); i++)
        {
            if (opponentPlayer.handZone.GetCard(i) is MonsterCard monster)
            {
                monsterCardsInHand.Add((monster, i));
            }
        }
        
        if (monsterCardsInHand.Count == 0)
        {
            Console.WriteLine("[IA] Pas de monstres à jouer en main");
            // Enregistrer l'action de l'IA pour les réponses
            lastActionDescription = "Passer la phase Main (pas de monstres à jouer)";
            lastActionPlayer = "IA";
            return;
        }
        
        // Trier par ATK descendant
        var sortedMonsters = monsterCardsInHand.OrderByDescending(x => x.card.AttackPoints);
        
        foreach (var (monster, handIndex) in sortedMonsters)
        {
            // Trouver une zone libre
            for (int boardIndex = 0; boardIndex < 5; boardIndex++)
            {
                if (opponentPlayer.monsterZone.GetCard(boardIndex) == null)
                {
                    // Jouer la carte
                    if (board.NormalPlaceMonsterCard(AI_PLAYER_INDEX, boardIndex, monster))
                    {
                        opponentPlayer.handZone.RemoveCard(monster);
                        Console.WriteLine($"[IA] Joue {monster.Name} (ATK: {monster.AttackPoints}) sur la zone {boardIndex}");
                        return; // Une seule carte par tour pour garder simple
                    }
                }
            }
        }
        
        Console.WriteLine("[IA] Aucune zone libre pour jouer une carte");
        // Enregistrer l'action de l'IA pour les réponses
        lastActionDescription = "Passer la phase Main (aucune zone libre)";
        lastActionPlayer = "IA";
    }
    
    private void AIPlayBattlePhase()
    {
        var aiMonsters = new List<(MonsterCard card, int index)>();
        
        // Récupérer tous les monstres de l'IA
        for (int i = 0; i < 5; i++)
        {
            if (opponentPlayer.monsterZone.GetCard(i) is MonsterCard monster)
            {
                aiMonsters.Add((monster, i));
            }
        }
        
        if (aiMonsters.Count == 0)
        {
            Console.WriteLine("[IA] Aucun monstre ne peut attaquer");
            return;
        }
        
        foreach (var (aiMonster, aiIndex) in aiMonsters)
        {
            // Chercher un monstre adverse à attaquer
            bool foundTarget = false;
            for (int humanIndex = 0; humanIndex < 5; humanIndex++)
            {
                if (currentPlayer.monsterZone.GetCard(humanIndex) is MonsterCard humanMonster)
                {
                    Console.WriteLine($"[IA] {aiMonster.Name} (ATK: {aiMonster.AttackPoints}) attaque {humanMonster.Name} (DEF: {humanMonster.DefensePoints})");
                    
                    // Créer le contexte de combat
                    var context = new CardContext
                    {
                        SourcePlayer = opponentPlayer,
                        TargetPlayer = currentPlayer,
                        SourceCard = aiMonster,
                        TargetCard = humanMonster
                    };
                    
                    // Exécuter le combat avec notre nouvelle méthode
                    ExecuteMonsterCombat(aiMonster, humanMonster, context);
                    
                    // Enregistrer l'action de l'IA pour les réponses
                    lastActionDescription = $"Attaquer avec {aiMonster.Name} (ATK: {aiMonster.AttackPoints}) VS {humanMonster.Name} (DEF: {humanMonster.DefensePoints})";
                    lastActionPlayer = "IA";
                    
                    foundTarget = true;
                    break; // Un combat par monstre
                }
            }
            
            if (!foundTarget)
            {
                // Attaque directe
                int damage = aiMonster.AttackPoints;
                currentPlayer.TakeDamage(damage);
                Console.WriteLine($"[IA] {aiMonster.Name} attaque directement ! {damage} dégâts. PV joueur: {currentPlayer.LifePoints}");
            }
        }
    }
    
    /// <summary>
    /// Méthode utilitaire pour gérer les combats entre monstres
    /// </summary>
    private void ExecuteMonsterCombat(MonsterCard attacker, MonsterCard defender, CardContext context)
    {
        Console.WriteLine($"⚔️ === COMBAT === ⚔️");
        Console.WriteLine($"🐉 {attacker.Name} (ATK: {attacker.AttackPoints}) VS 🛡️ {defender.Name} (DEF: {defender.DefensePoints})");
        
        // Logique de combat basique
        if (attacker.AttackPoints > defender.DefensePoints)
        {
            // Attaquant gagne, défenseur détruit
            Console.WriteLine($"💥 {attacker.Name} détruit {defender.Name} !");
            
            // Envoyer le défenseur au cimetière
            var defenderPlayer = context.TargetPlayer as BoardPlayer;
            if (defenderPlayer != null)
            {
                // Trouver l'index du monstre défenseur
                for (int i = 0; i < 5; i++)
                {
                    if (defenderPlayer.monsterZone.GetCard(i) == defender)
                    {
                        defenderPlayer.monsterZone.RemoveCard(i);
                        defenderPlayer.SendCardToGrave(defender);
                        break;
                    }
                }
            }
            
            // L'attaquant reste sur le terrain
            Console.WriteLine($"✅ {attacker.Name} reste sur le terrain");
        }
        else if (attacker.AttackPoints < defender.DefensePoints)
        {
            // Défenseur gagne, attaquant détruit
            Console.WriteLine($"💥 {defender.Name} survit et détruit {attacker.Name} !");
            
            // Envoyer l'attaquant au cimetière
            var attackerPlayer = context.SourcePlayer as BoardPlayer;
            if (attackerPlayer != null)
            {
                // Trouver l'index du monstre attaquant
                for (int i = 0; i < 5; i++)
                {
                    if (attackerPlayer.monsterZone.GetCard(i) == attacker)
                    {
                        attackerPlayer.monsterZone.RemoveCard(i);
                        attackerPlayer.SendCardToGrave(attacker);
                        break;
                    }
                }
            }
            
            // Le défenseur reste sur le terrain
            Console.WriteLine($"✅ {defender.Name} reste sur le terrain");
        }
        else
        {
            // Égalité, les deux sont détruits
            Console.WriteLine($"💥 Combat nul ! Les deux monstres sont détruits !");
            
            // Détruire l'attaquant
            var attackerPlayer = context.SourcePlayer as BoardPlayer;
            if (attackerPlayer != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (attackerPlayer.monsterZone.GetCard(i) == attacker)
                    {
                        attackerPlayer.monsterZone.RemoveCard(i);
                        attackerPlayer.SendCardToGrave(attacker);
                        break;
                    }
                }
            }
            
            // Détruire le défenseur
            var defenderPlayer = context.TargetPlayer as BoardPlayer;
            if (defenderPlayer != null)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (defenderPlayer.monsterZone.GetCard(i) == defender)
                    {
                        defenderPlayer.monsterZone.RemoveCard(i);
                        defenderPlayer.SendCardToGrave(defender);
                        break;
                    }
                }
            }
        }
        
        Console.WriteLine($"⚔️ === FIN DU COMBAT === ⚔️");
    }
    
    void SwitchTurn()
    {
        BoardPlayer temp = currentPlayer;
        currentPlayer = opponentPlayer;
        opponentPlayer = temp;
        Console.WriteLine($"C'est maintenant au tour de {GetCurrentPlayerName()}");
    }

    int GetCurrentPlayerIndex()
    {
        return (currentPlayer == board.GetPlayer(0)) ? 0 : 1;
    }

    string GetCurrentPlayerName()
    {
        int playerIndex = GetCurrentPlayerIndex();
        return playerIndex == HUMAN_PLAYER_INDEX ? "Joueur Humain" : "IA";
    }

    void ResolveEffectStack()
    {
        var stackManager = EffectStackManager.Instance;
        if (stackManager.MainStack.IsEmpty)
        {
            Console.WriteLine("La pile d'effets est vide.");
            return;
        }

        Console.WriteLine("Résolution de la pile d'effets...");
        stackManager.ResolveAllEffects();
        Console.WriteLine("✓ Pile d'effets résolue !");
        ShowGameState();
    }

    void CounterLastEffect()
    {
        var stackManager = EffectStackManager.Instance;
        if (stackManager.MainStack.IsEmpty)
        {
            Console.WriteLine("Aucun effet à annuler dans la pile.");
            return;
        }

        bool success = stackManager.CounterLastEffect();
        if (success)
        {
            Console.WriteLine("✓ Dernier effet annulé !");
        }
        else
        {
            Console.WriteLine("✗ Impossible d'annuler l'effet.");
        }
        ShowEffectStack();
    }

    void ActivateCounterEffect(int handIndex, int effectIndex)
    {
        if (handIndex < 0 || handIndex >= currentPlayer.handZone.GetCardCount())
        {
            Console.WriteLine("Index de carte en main invalide.");
            return;
        }

        CardModel card = currentPlayer.handZone.GetCard(handIndex);
        if (card.Effects.Count == 0)
        {
            Console.WriteLine($"{card.Name} n'a aucun effet.");
            return;
        }

        if (effectIndex < 0 || effectIndex >= card.Effects.Count)
        {
            Console.WriteLine("Index d'effet invalide.");
            return;
        }

        // Créer le contexte
        var context = new CardContext(card, currentPlayer, board.PhaseModelManager);

        // Ajouter avec priorité élevée pour les contre-effets
        string reason;
        bool success = EnhancedEffectService.TryActivateEffectToStack(card, effectIndex, context, out reason, priority: 10);

        if (success)
        {
            Console.WriteLine($"✓ Effet de contre '{card.Effects[effectIndex].Name}' ajouté à la pile avec priorité élevée !");
            
            // Retirer la carte de la main si c'est un sort
            if (card is SpellCard)
            {
                currentPlayer.RemoveCardFromHand(card);
                currentPlayer.SendCardToGrave(card);
                Console.WriteLine($"{card.Name} a été envoyée au cimetière.");
            }
            
            ShowEffectStack();
        }
        else
        {
            Console.WriteLine($"✗ Impossible d'activer l'effet de contre : {reason}");
        }
    }

    void ShowEffectStack()
    {
        var stackManager = EffectStackManager.Instance;
        var pendingEffects = stackManager.MainStack.GetPendingEffects().ToList();
        
        if (pendingEffects.Count == 0)
        {
            Console.WriteLine("--- Pile d'effets vide ---");
            return;
        }

        Console.WriteLine("--- Pile d'effets (du plus récent au plus ancien) ---");
        for (int i = 0; i < pendingEffects.Count; i++)
        {
            var effect = pendingEffects[i];
            string priority = effect.Priority > 0 ? $" [Priorité: {effect.Priority}]" : "";
            string cancelable = effect.CanBeCancelled ? " [Non-annulable]" : " [Non-annulable]";
            Console.WriteLine($"[{i}] {effect.Effect.Name} de {effect.SourceCard.Name}{priority}{cancelable}");
        }
    }
    
    /// <summary>
    /// Donne à l'adversaire la possibilité de répondre avec des effets
    /// </summary>
    void GiveOpponentResponseOpportunity()
    {
        BoardPlayer opponent = GetCurrentPlayerIndex() == HUMAN_PLAYER_INDEX ? opponentPlayer : currentPlayer;
        string opponentName = GetCurrentPlayerIndex() == HUMAN_PLAYER_INDEX ? "IA" : "Joueur Humain";
        
        // Afficher l'action à laquelle on répond
        if (!string.IsNullOrEmpty(lastActionDescription))
        {
            Console.WriteLine();
            Console.WriteLine("🎯 === ACTION À LAQUELLE RÉPONDRE ===");
            Console.WriteLine($"👤 {lastActionPlayer}");
            Console.WriteLine($"⚡ {lastActionDescription}");
            Console.WriteLine("=====================================");
            Console.WriteLine();
        }
        
        Console.WriteLine($"🎯 {opponentName} peut maintenant répondre !");
        
        if (GetCurrentPlayerIndex() == AI_PLAYER_INDEX)
        {
            // C'est le tour de l'IA, l'humain peut répondre
            Console.WriteLine("💬 Voulez-vous répondre avec un effet ? (y/n)");
            string response = Console.ReadLine()?.ToLower();
            
            if (response == "y" || response == "oui")
            {
                // Afficher à nouveau l'action à laquelle on répond
                if (!string.IsNullOrEmpty(lastActionDescription))
                {
                    Console.WriteLine();
                    Console.WriteLine("🎯 === VOUS RÉPONDEZ À ===");
                    Console.WriteLine($"👤 {lastActionPlayer}");
                    Console.WriteLine($"⚡ {lastActionDescription}");
                    Console.WriteLine("===========================");
                    Console.WriteLine();
                }
                
                ShowResponseOptions();
                
                string action = Console.ReadLine();
                if (!string.IsNullOrEmpty(action))
                {
                    if (action == "passer" || action == "pass")
                    {
                        Console.WriteLine("✅ Aucune réponse, on continue...");
                    }
                    else
                    {
                        ProcessCommand(action);
                        // Après la réponse, donner à nouveau la possibilité de répondre
                        Console.WriteLine("🎯 Voulez-vous continuer à répondre ? (y/n)");
                        string continueResponse = Console.ReadLine()?.ToLower();
                        if (continueResponse == "y" || continueResponse == "oui")
                        {
                            GiveOpponentResponseOpportunity(); // Récursion pour chaîner les effets
                        }
                    }
                }
            }
            else
            {
                // Aucune réponse du joueur, exécuter la pile d'effets
                Console.WriteLine("✅ Aucune réponse du joueur, exécution de la pile d'effets...");
                ExecuteEffectStack();
            }
        }
        else
        {
            // C'est le tour du joueur humain, l'IA peut répondre
            Console.WriteLine("🤖 L'IA réfléchit à une réponse...");
            System.Threading.Thread.Sleep(1500); // Petite pause pour l'immersion
            
            // L'IA décide si elle veut répondre
            if (ShouldAIRespond())
            {
                Console.WriteLine("🤖 L'IA décide de répondre !");
                ExecuteAIResponse();
            }
            else
            {
                Console.WriteLine("🤖 L'IA ne répond pas.");
                // Aucune réponse de l'IA, exécuter la pile d'effets
                Console.WriteLine("✅ Aucune réponse de l'IA, exécution de la pile d'effets...");
                ExecuteEffectStack();
            }
        }
    }
    
    /// <summary>
    /// Détermine si l'IA doit répondre
    /// </summary>
    bool ShouldAIRespond()
    {
        // Logique simple : l'IA répond 70% du temps si elle a des cartes en main
        if (opponentPlayer.handZone.GetCardCount() == 0) return false;
        
        Random rand = new Random();
        return rand.Next(100) < 70;
    }
    
    /// <summary>
    /// Exécute la réponse de l'IA
    /// </summary>
    void ExecuteAIResponse()
    {
        // L'IA choisit une carte au hasard pour répondre
        if (opponentPlayer.handZone.GetCardCount() > 0)
        {
            Random rand = new Random();
            int randomCardIndex = rand.Next(opponentPlayer.handZone.GetCardCount());
            CardModel randomCard = opponentPlayer.handZone.GetCard(randomCardIndex);
            
            if (randomCard.Effects.Count > 0)
            {
                // L'IA active un effet
                int randomEffectIndex = rand.Next(randomCard.Effects.Count);
                var context = new CardContext(randomCard, opponentPlayer, board.PhaseModelManager);
                
                string reason;
                if (EnhancedEffectService.TryActivateEffectToStack(randomCard, randomEffectIndex, context, out reason))
                {
                    Console.WriteLine($"🤖 L'IA active l'effet '{randomCard.Effects[randomEffectIndex].Name}' de {randomCard.Name} !");
                    
                    // Enregistrer l'action de l'IA pour les réponses
                    lastActionDescription = $"Activer l'effet '{randomCard.Effects[randomEffectIndex].Name}' de {randomCard.Name}";
                    lastActionPlayer = "IA";
                    
                    // Retirer la carte si c'est un sort
                    if (randomCard is SpellCard)
                    {
                        opponentPlayer.RemoveCardFromHand(randomCard);
                        opponentPlayer.SendCardToGrave(randomCard);
                    }
                    
                    // Donner au joueur humain la possibilité de répondre à son tour
                    Console.WriteLine("🎯 Vous pouvez maintenant répondre à la réponse de l'IA !");
                    GiveOpponentResponseOpportunity();
                }
            }
            else
            {
                // L'IA joue un monstre si possible
                if (randomCard is MonsterCard && HasEmptyMonsterSlot(AI_PLAYER_INDEX))
                {
                    int emptySlot = FindEmptyMonsterSlot(AI_PLAYER_INDEX);
                    if (board.NormalPlaceMonsterCard(AI_PLAYER_INDEX, emptySlot, randomCard as MonsterCard))
                    {
                        opponentPlayer.handZone.RemoveCard(randomCard);
                        Console.WriteLine($"🤖 L'IA joue {randomCard.Name} en réponse !");
                        
                        // Enregistrer l'action de l'IA pour les réponses
                        lastActionDescription = $"Jouer le monstre {randomCard.Name} (ATK: {randomCard.AttackPoints} / DEF: {randomCard.DefensePoints})";
                        lastActionPlayer = "IA";
                        
                        // Donner au joueur humain la possibilité de répondre
                        Console.WriteLine("🎯 Vous pouvez maintenant répondre à la réponse de l'IA !");
                        GiveOpponentResponseOpportunity();
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// Vérifie s'il y a un slot monstre vide
    /// </summary>
    bool HasEmptyMonsterSlot(int playerIndex)
    {
        var player = board.GetPlayer(playerIndex);
        return player.monsterZone.Cards.Count < 5; // Maximum 5 monstres
    }
    
    /// <summary>
    /// Trouve un slot monstre vide
    /// </summary>
    int FindEmptyMonsterSlot(int playerIndex)
    {
        var player = board.GetPlayer(playerIndex);
        for (int i = 0; i < 5; i++)
        {
            if (!player.monsterZone.Cards.ContainsKey(i))
                return i;
        }
        return -1; // Aucun slot vide
    }
    
    /// <summary>
    /// Affiche toutes les options disponibles pour répondre
    /// </summary>
    void ShowResponseOptions()
    {
        Console.WriteLine();
        Console.WriteLine("🎮 === OPTIONS DE RÉPONSE DISPONIBLES ===");
        Console.WriteLine();
        
        // Afficher les cartes en main avec leurs effets
        Console.WriteLine("📚 CARTES EN MAIN :");
        if (currentPlayer.handZone.GetCardCount() == 0)
        {
            Console.WriteLine("   ❌ Aucune carte en main");
        }
        else
        {
            for (int i = 0; i < currentPlayer.handZone.GetCardCount(); i++)
            {
                CardModel card = currentPlayer.handZone.GetCard(i);
                string cardType = card is MonsterCard ? "🐉 MONSTRE" : "✨ SORT";
                string effectsInfo = card.Effects.Count > 0 ? $" [⚡{card.Effects.Count} effet(s)]" : "";
                
                Console.WriteLine($"   [{i}] {cardType} {card.Name}{effectsInfo}");
                
                // Afficher les effets de la carte
                if (card.Effects.Count > 0)
                {
                    for (int j = 0; j < card.Effects.Count; j++)
                    {
                        var effect = card.Effects[j];
                        var context = new CardContext(card, currentPlayer, board.PhaseModelManager);
                        bool canActivate = effect.CanExecute(context);
                        string status = canActivate ? "✅" : "❌";
                        
                        Console.WriteLine($"      [{i}][{j}] {status} {effect.Name} - {effect.Description}");
                    }
                }
            }
        }
        
        Console.WriteLine();
        Console.WriteLine("🎯 ACTIONS POSSIBLES :");
        Console.WriteLine("   • effect [index_main] [index_effet] - Activer un effet");
        Console.WriteLine("   • play [index_main] [index_plateau] - Jouer un monstre");
        Console.WriteLine("   • counter last - Annuler le dernier effet");
        Console.WriteLine("   • stack - Voir la pile d'effets");
        Console.WriteLine("   • show hand - Voir votre main");
        Console.WriteLine("   • show board - Voir le plateau");
        Console.WriteLine("   • passer/pass - Ne pas répondre");
        Console.WriteLine();
        Console.WriteLine("💡 EXEMPLES :");
        Console.WriteLine("   • effect 0 0 - Activer le 1er effet de la 1ère carte");
        Console.WriteLine("   • play 2 1 - Jouer la 3ème carte sur la zone 1");
        Console.WriteLine("   • counter last - Annuler le dernier effet joué");
        Console.WriteLine();
        Console.WriteLine("🎯 === RÉPONDRE À ===");
        Console.WriteLine($"👤 {lastActionPlayer}");
        Console.WriteLine($"⚡ {lastActionDescription}");
        Console.WriteLine("=====================");
        Console.WriteLine();
        Console.Write("🎮 Votre action : ");
    }
    
    /// <summary>
    /// Exécute automatiquement la pile d'effets quand personne ne répond plus
    /// </summary>
    void ExecuteEffectStack()
    {
        var stackManager = EffectStackManager.Instance;
        
        if (stackManager.MainStack.IsEmpty)
        {
            Console.WriteLine("📋 Pile d'effets vide, rien à exécuter.");
            return;
        }
        
        Console.WriteLine();
        Console.WriteLine("⚡ === EXÉCUTION AUTOMATIQUE DE LA PILE D'EFFETS ===");
        Console.WriteLine($"📋 {stackManager.MainStack.PendingCount} effet(s) en attente");
        
        // Afficher la pile avant exécution
        ShowEffectStack();
        
        Console.WriteLine();
        Console.WriteLine("🚀 Exécution des effets...");
        
        try
        {
            // Exécuter tous les effets de la pile
            stackManager.ResolveAllEffects();
            Console.WriteLine("✅ Pile d'effets exécutée avec succès !");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"❌ Erreur lors de l'exécution de la pile : {ex.Message}");
        }
        
        // Afficher l'état du jeu après exécution
        ShowGameState();
        
        Console.WriteLine("🎯 La pile d'effets a été exécutée automatiquement !");
    }
}
