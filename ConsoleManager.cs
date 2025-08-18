using System;
using System.Collections.Generic;
using System.Linq;

public class ConsoleManager
{
    private Board board;
    private BoardPlayer currentPlayer;
    private BoardPlayer opponentPlayer;
    private bool isRunning = true;

    public void Start()
    {
        Console.WriteLine("Bienvenue dans le jeu de cartes en console !");
        
        RegisterGameElements();
        
        board = new Board();
        board.PhaseModelManager = new PhaseModelManager();

        board.PhaseModelManager.OnPhaseStart += HandlePhaseStart;
        board.PhaseModelManager.OnPhaseChange += HandlePhaseChange;

        currentPlayer = board.GetPlayer(0);
        opponentPlayer = board.GetPlayer(1);
        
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
            Console.Write("> ");
            string command = Console.ReadLine();
            if (!string.IsNullOrEmpty(command))
            {
                ProcessCommand(command);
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

        attacker.Attack(context);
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
            
            // Retirer la carte de la main si c'est un sort
            if (card is SpellCard)
            {
                currentPlayer.RemoveCardFromHand(card);
                currentPlayer.SendCardToGrave(card);
                Console.WriteLine($"{card.Name} a été envoyée au cimetière.");
            }
            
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
        Console.WriteLine($"--- Plateau de Joueur 0 ({board.GetPlayer(0).LifePoints} PV) ---");
        foreach(var pair in board.GetPlayer(0).monsterZone.Cards)
        {
            Console.WriteLine($"Slot {pair.Key}: {pair.Value.Name} (ATK: {pair.Value.AttackPoints} / DEF: {pair.Value.DefensePoints})");
        }

        Console.WriteLine($"--- Plateau de Joueur 1 ({board.GetPlayer(1).LifePoints} PV) ---");
        foreach(var pair in board.GetPlayer(1).monsterZone.Cards)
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
        return $"Joueur {GetCurrentPlayerIndex()}";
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
            string cancelable = effect.CanBeCancelled ? " [Annulable]" : " [Non-annulable]";
            Console.WriteLine($"[{i}] {effect.Effect.Name} de {effect.SourceCard.Name}{priority}{cancelable}");
        }
    }
}
