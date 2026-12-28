ent-StationAnchorBase = station anchor
    .desc = Prevents stations from moving.
    .suffix = Над

ent-StationAnchorIndestructible = { ent-StationAnchorBase }
    .desc = { ent-StationAnchorBase.desc }
    .suffix = Неразрушимый, Не требует питания

ent-StationAnchor = { ent-StationAnchorBase }
    .desc = { ent-StationAnchorBase.desc }
    .suffix = { ent-StationAnchorBase.suffix }

ent-StationAnchorOff = { ent-StationAnchorBase }
    .desc = { ent-StationAnchorBase.desc }
    .suffix = Выключен
