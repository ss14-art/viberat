zzzz-the =
    { PROPER($ent) ->
       *[false] { $ent }
        [true] { $ent }
    }
zzzz-subject-pronoun =
    { GENDER($ent) ->
        [male] он
        [female] она
        [epicene] они
       *[neuter] оно
    }
zzzz-object-pronoun =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }
zzzz-dat-object =
    { GENDER($ent) ->
        [male] ему
        [female] ей
        [epicene] им
       *[neuter] ему
    }
zzzz-genitive =
    { GENDER($ent) ->
        [male] него
        [female] неё
        [epicene] них
       *[neuter] него
    }
zzzz-possessive-pronoun =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }
zzzz-possessive-adjective =
    { GENDER($ent) ->
        [male] его
        [female] её
        [epicene] их
       *[neuter] его
    }
zzzz-reflexive-pronoun =
    { GENDER($ent) ->
        [male] сам
        [female] сама
        [epicene] сами
       *[neuter] само
    }
zzzz-conjugate-be =
    { GENDER($ent) ->
        [epicene] есть
       *[other] есть
    }
zzzz-conjugate-have =
    { GENDER($ent) ->
        [epicene] имеют
       *[other] имеет
    }
zzzz-conjugate-basic =
    { GENDER($ent) ->
        [epicene] { $first }
       *[other] { $second }
    }
zzzz-a = { PROPER($ent) ->
       *[false] { $ent }
        [true] { $ent }
    }
