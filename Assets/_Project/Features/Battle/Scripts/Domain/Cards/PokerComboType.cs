/// <summary>
/// Les 9 combinaisons du poker classique, classées par force croissante.
/// </summary>
public enum PokerComboType
{
    Invalid = -1,      // Sélection vide ou null
    HighCard = 0,      // Carte haute (pas de combinaison)
    Pair = 1,          // Paire (2 cartes de même valeur)
    TwoPair = 2,       // Double paire (2 paires)
    ThreeOfAKind = 3,  // Brelan (3 cartes de même valeur)
    Straight = 4,      // Suite (5 cartes consécutives)
    Flush = 5,         // Couleur (5 cartes de même enseigne)
    FullHouse = 6,     // Full (un brelan + une paire)
    FourOfAKind = 7,   // Carré (4 cartes de même valeur)
    StraightFlush = 8  // Quinte flush (5 cartes consécutives, même enseigne)
}