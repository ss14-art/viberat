health-change-display =
    { $deltasign ->
        [-1] [color= Зеленый]{ NATURALFIXED($amount, 2) }ZTOKEN1ZZZ { $kind }
       *[1] [color= красный]{ NATURALFIXED($amount, 2) }ZTOKEN1ZZZ { $kind }
    }
