roles-antag-changeling-name = Генокрад
roles-antag-changeling-objective = Используйте перемещение фигур и мутации, чтобы спрятаться среди экипажа и пожирать их незаметно.
changeling-devour-attempt-failed-cannot-devour = Мы не можем это съесть!
changeling-devour-attempt-failed-already-devoured = Мы уже поглотили это тело!
changeling-devour-attempt-failed-devoured-recently = Это тело слишком искалечено, чтобы его поглотить!
changeling-devour-attempt-failed-not-dead = Это тело еще живо! Мы не можем потреблять его живым!
changeling-devour-attempt-failed-rotting = У этого трупа только гниющая биомасса.
changeling-devour-attempt-failed-protected = Биомасса жертвы защищена броней!
changeling-devour-attempt-failed-no-space = Мы превысили максимальное количество маскировки!
changeling-devour-begin-windup-self = Наша жуткая пасть раскрывается с неземным голодом.
changeling-devour-begin-windup-others = У { $user } открывается жуткая пасть, полная нечеловеческого голода.
changeling-devour-begin-consume-self = Наш странный рот глубоко копается в жертве.
changeling-devour-begin-consume-others = Жуткая пасть { $user } вгрызается в жертву.
changeling-devour-consume-complete-self = { $slotsLeft ->
                    [1] Biomass consumed. We must purge identities to obtain more.
                    *[other] Our uncanny mouth retreats. Biomass consumed.
                   }
changeling-devour-consume-complete-others = Жуткая пасть { $user } скрывается.
changeling-devour-doafter-windup = [color=red]{ CAPITALIZE(POSS-ADJ($user)) } лицо раскалывается, готовясь к пиру![/color]
changeling-devour-doafter = [color=red]{ CAPITALIZE(SUBJECT($user)) } { CONJUGATE-BE($user) } Ворваться в плоть {$target}![/color]
changeling-transform-attempt-self = Наши кости хрустят, мышцы рвутся, одна плоть превращается в другую.
changeling-transform-attempt-others = У { $user } хрустят кости, рвутся мышцы, и тело принимает чужой облик.
changeling-transform-doafter = [color=red]Поверхность { POSS-ADJ($user) } skin is melting, taking another shape.[/color]
changeling-transform-bui-select-entity = { $entity }
changeling-transform-bui-drop-identity-menu = Избавиться от поглощённой личности.
changeling-transform-bui-drop-identity-entity = Избавиться от { $entity }
changeling-transform-bui-drop-identity-entity-popup = Мы упали {$entity} Из нашей памяти.
changeling-transform-bui-drop-identity-cannot-drop = Мы не можем отказаться от нашей нынешней идентичности.
changeling-voice-mimic-window-title = Голосовая мимикрия
changeling-flesh-clothing-removed-popop = { CAPITALIZE($item) } распадается на ошмётки плоти!
changeling-flesh-clothing-examine-wearer = [color=crimson]Этот предмет замаскированная часть вашего тела. Он исчезнет, если вы его снимете![/color]
changeling-flesh-clothing-alert-name = Одежда из плоти
changeling-flesh-clothing-alert-desc = Нажмите, чтобы переключить имитацию одежды.
changeling-biodegrade-used-popup = {CAPITALIZE($user)} выкидывает кислоту {POSS-ADJ($user)} {$restraint}!
changeling-biodegrade-used-popup-self = Мы выплевывали кислоту из-за нас {$restraint}!
changeling-takeover-not-dead = Это тело еще живо! Мы не можем заразить его живым.
changeling-takeover-is-changeling = Это тело отвергает наши попытки взять верх!
changeling-takeover-start-others = {CAPITALIZE(SUBJECT($user))} начинает ползать внутри трупа!
changeling-takeover-doafter = [color=red]{ CAPITALIZE(SUBJECT($user)) } { CONJUGATE-BE($user) } ползать внутри {$target}![/color]
changeling-sting-success = Мы молча жалим {$target}!
changeling-sting-hemotoxin = Вы чувствуете острую боль в груди!
changeling-fake-mindshield-enabled = Мы излучаем фальшивые волны на щите разума.
changeling-fake-mindshield-disabled = We stop emitting fake mindshield waves.
changeling-not-enough-chemicals = У нас недостаточно химикатов.
changeling-fleshtomb-not-dead = Мы можем только закопать труп.
changeling-rapid-recovery-dead = Мы недостаточно сильны.
changeling-rapid-recovery-in-horror-form = Наша форма уже быстро исцеляется.
changeling-adaptive-camouflage-in-horror-form = Нам не нужно прятаться!
changeling-action-fail-generic = Мы не можем сделать это прямо сейчас.
changeling-action-fail-on-fire = Мы не можем сделать это, пока горим!
changeling-paused-map-name = Карта хранения личностей генокрада
changeling-cocoon-success = Мы заперли {$target} В мясистой гробнице.
changeling-cocoon-doafter = [color=red]{ CAPITALIZE(SUBJECT($user)) } { CONJUGATE-BE($user) } покрытие { $target } В плотской массе![/color]
changeling-rapid-recovery-doafter = [color=red]{ CAPITALIZE(POSS-ADJ($user)) } Плоть извивается и судорожно! [/color]
changeling-horror-alert-time-name = Оставшееся время
changeling-horror-alert-time-desc = Когда счетчик достигнет 0, мы исчерпаем свои силы.
changeling-horror-force-transform-self = Наша энергия истощена, мы больше не можем поддерживать эту форму.
changeling-horror-force-transform-others = Плоть { CAPITALIZE(POSS-ADJ($user)) } быстро сморщивается и умирает.
changeling-horror-transform-fail = У нас недостаточно ДНК, чтобы раскрыть себя.
