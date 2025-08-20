using System;

/// <summary>
/// Interface simplifiée pour les zones de cartes
/// Version console sans Unity
/// </summary>
public interface ICardZone
{
    void AddCard(CardModel card);
    void AddCard(CardModel card, int index);
    CardModel GetCard(int index);
    void RemoveCard(int index);
    int GetCardCount();
}
