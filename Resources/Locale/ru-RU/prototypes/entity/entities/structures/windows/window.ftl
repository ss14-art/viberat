ent-BaseWindowStructure = window
    .desc = Don't smudge up the glass down there.

ent-Window = { ent-BaseWindowStructure }
    .desc = { ent-BaseWindowStructure.desc }

ent-TintedWindow = тонированное окно
    .desc = { ent-BaseWindowStructure.desc }

ent-BaseWindowStructureDirectional = directional window
    .desc = Don't smudge up the glass down there.

ent-WindowDirectional = { ent-BaseWindowStructureDirectional }
    .desc = { ent-BaseWindowStructureDirectional.desc }

ent-WindowDirectionalCorner = { ent-BaseWindowStructureDirectional }
    .desc = { ent-BaseWindowStructureDirectional.desc }
    .suffix = Угол

ent-WindowFrostedDirectional = направленное матовое окно
    .desc = Смотри не заляпай.

ent-WindowFrostedDirectionalCorner = { ent-WindowFrostedDirectional }
    .desc = { ent-WindowFrostedDirectional.desc }
    .suffix = Угол

ent-WindowDiagonal = { ent-BaseWindowStructure }
    .desc = { ent-BaseWindowStructure.desc }
    .suffix = По диагонали
