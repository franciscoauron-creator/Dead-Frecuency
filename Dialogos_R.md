# Dead Frequency · Todos los diálogos de R

> **Textos anteriores.** Desde el 29-12-2026 manda [[Dialogos]] (historia nueva). Este documento se conserva por los nombres de los audios.

Sacados del juego (Unity) el 21-11-2026. Junto a cada frase, el **archivo de audio** que el juego busca.
Van en `dead-frequency-unity/Assets/Resources/Audio/` (cintas, radio y archivo) salvo las escenas entre noches (`i_…`), que van en `Assets/Resources/Story/Voice/` sin el `voice/` delante. Sin cambiar el nombre; .mp3, .wav u .ogg valen, pero solo uno por nombre.
✔ = ya existe · ✘ = falta (ahora suena sin voz / con estática) · — = solo texto, el juego no reproduce voz.

Reglas de nombres:
- Cintas y llamadas de radio: `voice/<id>_<nº de frase>` (empieza en 0). Respuestas a una opción: `voice/<id>_c<nº de opción>_<nº de frase>`.
- Escenas entre noches: `Story/Voice/i_<escena>_<nº de página>_<nº de frase>`.
- Grabaciones del archivo (noche 3): `cintas/<id>` (un archivo por grabación entera).

## 1. Antes de empezar

**[Intro · llamada al llegar a casa]** — solo texto
- «Mikel. Estás contratado. Empiezas esta noche.»

**[Nota en la oficina, noche 1]** — solo texto
- «Bienvenido al turno de noche. La emisora lleva cerrada desde el 83, pero el equipo sigue encendido. No toques nada que no entiendas. Mi voz solo sale por 1590. Si alguien te habla con mi voz en otra frecuencia, no soy yo: no le contestes. — R.» (cambiado el 02-12: antes decía «Si la radio te habla en otra frecuencia, NO contestes», y en la noche 4 tararear al Coro en 610 es lo correcto)

## 2. Cintas de cada noche

**[Noche 1 · CINTA «PARA EL TURNO DE NOCHE»]** (id `tutorial_n1`)
| Archivo | | Frase |
|---|---|---|
| `voice/tutorial_n1_0` | ✔ | Hola, hola... ¿se oye? Bien. Soy yo, el que te llamó por el anuncio. Bienvenido a la Estación Kilohercio. Te he grabado esta cinta para tu primera noche. |
| `voice/tutorial_n1_1` | ✔ | Lo básico: en el teclado que tienes delante, la tecla Q cierra la puerta izquierda y la E, la derecha. Cerradas tiran mucho del generador, y el generador es muy viejo. |
| `voice/tutorial_n1_2` | ✔ | La A y la D encienden la luz de cada pasillo, correspondientemente. Con la barra espaciadora enciendes la pantalla de las cámaras. |
| `voice/tutorial_n1_3` | ✔ | Tu trabajo es vigilarlos. De noche, los animatrónicos de la emisora se mueven. Esta noche solo uno: el Locutor. Una radio vieja con traje y micrófono. Fue la estrella de «La Hora Kilohercio». |
| `voice/tutorial_n1_4` | ✔ | Viene siempre por la izquierda. Cerrar la puerta lo frena, pero no se irá: se quedará ahí, llamando. Solo hay una forma de echarlo: la radio. |
| `voice/tutorial_n1_5` | ✔ | Te hablará con buenos modales. Siempre fue muy educado. Desde el último directo, hace ocho años, no ha dejado de buscar público. No se lo des. |
| `voice/tutorial_n1_6` | ✔ | Para evitar que llegue a tu oficina, enciende la radio con la R y busca su voz en el dial. Cuando la tengas, pulsa REPELER. Se marchará y saltará a otra frecuencia, así que tendrás que volver a buscarla. |
| `voice/tutorial_n1_7` | ✔ | El generador tiene tres fusibles: uno para las puertas, otro para las luces y otro para la radio. Cuanto más los uses, antes se funden. |
| `voice/tutorial_n1_8` | ✔ | Si uno se funde, ve a la cámara 6, la del generador, y reinícialo. Si se funden los tres a la vez, te quedas a oscuras. |
| `voice/tutorial_n1_9` | ✔ | Aguanta hasta las seis. Al amanecer vuelven a su sitio, como si no hubiera pasado nada. Mañana te dejo otra cinta. Firmado: R. |

**[Tras la noche 1 · LLAMADA POR LA RADIO DE LA OFICINA, 1590 · 06:02]** (escena `after1`, página 0; pantalla de llamada con la silueta de R y el retrato de Mikel)
| Archivo | | Frase |
|---|---|---|
| `voice/i_after1_0_0` | ✔ nueva | «¿Hola? ¿Hola? ¿Se me escucha? Felicidades, has aguantado la primera noche. Sabía que tú serías el indicado.» |
| `voice/i_after1_0_1` | ✔ nueva | «Como habrás notado, ese viejo generador casi no aguanta ya: apenas usas un poco la electricidad y ya se funde. Así que recuerda: no tengas mucho tiempo cerradas esas puertas.» |
| `voice/i_after1_0_2` | ✔ nueva | «Esta noche la radio hará ruidos. Hay más de una voz en el dial. Si oyes susurrar desde un pasillo, es que probablemente estará ahí. Siempre dice dónde está, así que estate atento.» |
| `voice/i_after1_0_3` | ✔ nueva | «Yo siempre andaré por la frecuencia 1590. Siempre. Apúntalo donde no se te borre.» |
| `voice/i_after1_0_4` | ✔ nueva | «Sé que probablemente tendrás bastantes preguntas, Mikel. Pero no te preocupes: todo se irá contestando a su debido tiempo. Descansa. Nos vemos.» |
| `voice/i_after1_0_5` | ✔ nueva | «Ah, y antes de que se me olvide: te he dejado tu primer cheque en el cajón. Cógelo cuando termines. Descansa, mañana será un día duro.» |
| — | — | (Cheque en el cajón) «Por la primera noche. — R.» |

**[Noche 2 · CINTA DE R.]** (id `briefing_n2`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n2_0` | ✔ tuya | Hola de nuevo, Mikel. ¿Has descansado bien? Seguro que sí. |
| `voice/briefing_n2_1` | ✔ tuya | Hoy se despierta Kila. Un oso-radio con una caja musical dentro. Llegó a la emisora en una caja, en el 81. Nadie la había pedido, pero bueno, aquí está. |
| `voice/briefing_n2_2` | ✔ tuya | Kila puede venir por cualquiera de las dos puertas. No soporta que la miren: mientras la vigiles por las cámaras, no puede moverse. Pero en cuanto apartas la mirada, empieza a correr. |
| `voice/briefing_n2_3` | ✔ tuya | Cuando llega a la puerta, se queda un buen rato esperando. Ciérrala a tiempo y te salvarás. No es muy amiga de la luz, así que no le ilumines mucho. |
| `voice/briefing_n2_4` | ✔ tuya | Sigue usando la radio. Cada uno habla en su propia frecuencia, y lo que dicen te da pistas de dónde puede estar. |
| `voice/briefing_n2_5` | ✔ tuya | Cuando tengas a alguien sintonizado, dale a CALMAR: lo tranquilizará un rato. REPELER lo apartará de la puerta. Pero recuerda: intenta reservarlo para el Locutor, ya que es la única manera de echarlo. |
| `voice/briefing_n2_6` | ✔ tuya | Si empiezas a recibir una llamada en la radio, ten cuidado con lo que contestas. Además, si oyes una caja de música, no la sigas. |
| `voice/briefing_n2_7` | ✔ tuya | Suerte esta noche. Firmado: R. |

**[Noche 3 · el archivo]** → sección 4.

**[Noche 4 · CINTA DE R. (el Coro)]** (id `briefing_n3`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n3_0` | ✔ | Cuarto turno. Anoche lo viste tras la cortina del archivo; hoy el Coro despierta del todo: tres cabezas bajo una misma túnica. Tres voces que nunca llegan a sonar completas. |
| `voice/briefing_n3_1` | ✔ | También llegó en una caja, en el 83. Fue lo último que entró en esta emisora antes del directo. No abras nunca esa túnica. |
| `voice/briefing_n3_2` | ✔ | El Coro no recorre los pasillos como los otros. Vive en la cabina del archivo de cintas, la cámara 2, detrás de una cortina. |
| `voice/briefing_n3_3` | ✔ | La mires o no, se va asomando poco a poco. Cuando la cabina se queda vacía, viene corriendo por el pasillo oeste. Usa CALMAR para que salga de la cortina más despacio, pero no te excedas. |
| `voice/briefing_n3_4` | ✔ | Cuando llegue a tu puerta, enciéndele la luz, aunque tengas la persiana bajada: es lo único que la espanta, y se irá cantando. No la dejes detrás de la persiana mucho rato: acabará rompiéndola. |
| `voice/briefing_n3_5` | ✔ | Y cuidado: cuando la echas, no vuelve a su cabina. Va a la sala del generador a destrozarlo. Búscala en la radio y pulsa CALMAR antes de que lo rompa: la sintonía la devuelve a su sitio. |
| `voice/briefing_n3_6` | ✔ | Y otra cosa: esta noche alguien te hablará con una voz muy parecida a la mía. Si no suena en 1590, ¡no la escuches! Ten cuidado, y suerte. Firmado: R. |

Cambio del 02-12: la antigua cinta `briefing_n4` no sonaba en ninguna noche, así que la trampa de 1570 llegaba sin aviso. Su última frase (`briefing_n4_3`) se ha copiado como `briefing_n3_6` y cierra la cinta del Coro. La frase anterior de `briefing_n3_6` («Mírala a menudo. Lo que más odia es sentirse vacía y sola», en femenino y contradictoria con «la mires o no») ya no se usa; su audio está en `backup_voces\guion_2026-12-02\`. Los audios `briefing_n4_0` a `_3` siguen en la carpeta, pero el juego ya no los usa.

**[Tras la noche 4 · CINTA SIN ETIQUETA, firmada «R.»]** (escena `after4`, página 0)
| Archivo | | Frase |
|---|---|---|
| `voice/i_after4_0_0` | ✔ | «Si estás oyendo esto, mañana es la noche del directo. No se ha perdido ni uno desde el 83.» |
| `voice/i_after4_0_1` | ✔ | «El Locutor pondrá la emisora en antena y buscará a alguien que le escuche. Si nadie le escucha... sale a buscar público.» |
| `voice/i_after4_0_2` | ✔ | «Cuando se encienda el cartel ON AIR, mira la cámara del Estudio A: allí pone en qué frecuencia emite. Sintonízala, escucha el código y tecléalo en el panel del estudio.» |
| `voice/i_after4_0_3` | ✔ | «Las demás cámaras no te servirán mientras emita. Escucha los pasos. Y aguanta hasta que se acabe el programa.» |

**[Noche 5 · CINTA DE R.]** (id `briefing_n5`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n5_0` | ✔ | Quinta noche. Es domingo, y los domingos «La Hora Kilohercio» iba en directo. El Locutor no lo ha olvidado. |
| `voice/briefing_n5_1` | ✔ | Cuando se encienda el cartel ON AIR, se cortarán todas las cámaras menos la del estudio, la 1A. |
| `voice/briefing_n5_2` | ✔ | En la 1A verás en qué frecuencia emite. Sintonízala: una voz de máquina dictará un código de cuatro cifras. Apúntalo y tecléalo en el panel de la cámara 1A antes de que acabe el directo. |
| `voice/briefing_n5_3` | ✔ | Si la audiencia lo abandona tres veces, vendrá a buscarte. Y Kila y el Coro siguen despiertos: no te olvides de ellos. Firmado: R. |

**[Noche 6 · CINTA DE R.]** (id `briefing_n6`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n6_0` | ✔ | Sexta noche. Sobreviviste al directo. Nadie lo había hecho desde el 83. Ahora los tres son más agresivos. |
| `voice/briefing_n6_1` | ✔ | El Coro sale antes de su cabina, y Kila avanza en cuanto apartas la vista. |
| `voice/briefing_n6_2` | ✔ | Reparte la atención: la cámara 2 para el Coro, las cámaras de las esquinas para Kila y la radio para el Locutor. |
| `voice/briefing_n6_3` | ✔ | Y no abuses de CALMAR: cada vez que lo usas funciona peor. Guárdalo para cuando lo necesites. Firmado: R. |

**[Tras la noche 6 · terminal]** — solo texto
- PARA_MIKEL.TXT: «Las cerraduras de la emisora se manejan desde el panel del Estudio A. La noche del directo, él las cerró todas con un código de tres frecuencias: una baja, una media y una alta. Las marcó con tonos, en antena. Alonso, Prieto y Cubero lo oyeron. Eran los mejores oídos de la provincia, y lo que queda de ellos todavía lo recuerda. Cuando calmes al Coro con la sintonía, cantará. Una voz por noche: la grave, la media y la aguda. Apunta las tres. Con ellas, la puerta principal se abre. Es la única puerta que te interesa. — R.»
- Nota de R. en MANTENIMIENTO_ANTENA.TXT: «Los aplausos de 1610 no son una emisión. Son la misma hora del 83, repitiéndose. Si se les invierte la fase en el momento exacto, se cancelan. Como dos ondas iguales y opuestas.»

**[Noche 7 · CINTA DE R.]** (id `briefing_n7`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n7_0` | ✔ | Séptima noche. Escucha bien: hay otra voz en el dial que se parece mucho a la mía. Demasiado. |
| `voice/briefing_n7_1` | ✔ | Si una voz por la radio te pide que abras una puerta, no es la mía. Yo nunca te lo pediría. Y la mía solo suena en 1590. |
| `voice/briefing_n7_2` | ✔ | Los fusibles se funden más deprisa. Cierra solo cuando veas a alguien, y vigila la cámara 6. Firmado: R. |

**[Tras la noche 7 · R., 1590 kHz]** (escena `after7`, página 0)
| Archivo | | Frase |
|---|---|---|
| `voice/i_after7_0_0` | ✔ | «Anoche alguien habló con mi voz. Lo oí desde aquí. Se parecía tanto a mí que me dio miedo.» |
| `voice/i_after7_0_1` | ✔ | «El Coro te va a cantar números. Tres voces: la grave, la media, la aguda. Baja, media, alta. Apúntalos en orden.» |
| `voice/i_after7_0_2` | ✔ | «Si esa otra voz te ofrece un camino para llegar hasta mí... no lo cojas. No bajes. No me busques.» |
| `voice/i_after7_0_3` | ✔ | «Quedan tres noches. En el archivo hay una cinta. Escúchala entera. Y luego cuéntaselo a todos.» |

**[Noche 8 · CINTA DE R.]** (id `briefing_n8`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n8_0` | ✔ | Octava noche. Están muy despiertos: todo pasa más rápido, los pasos, los golpes, los susurros. |
| `voice/briefing_n8_1` | ✔ | Esta noche entrará una señal antigua: la cinta del último directo, el 13 de noviembre de 1983. Si puedes, escúchala entera. |
| `voice/briefing_n8_2` | ✔ | Pero no te descuides: mientras escuchas, ellos siguen moviéndose. Firmado: R. |

**[Tras la noche 8 · cinta del 13/11/83, cara A]** — solo texto
- (R de fondo) «¡Corta! ¡Corta la señal!»

**[Noche 9 · CINTA DE R.]** (id `briefing_n9`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n9_0` | ✔ | Novena noche. Casi lo tienes. Hoy no hay nada nuevo: solo ellos tres, más rápidos que nunca. |
| `voice/briefing_n9_1` | ✔ | Usa todo lo que sabes: la luz para el Coro y la sintonía si va al generador; la puerta para Kila; la radio para el Locutor; y los fusibles, siempre a punto. |
| `voice/briefing_n9_2` | ✔ | Mañana es la última noche. Esta noche te llamaré, en 1590, para explicarte cómo acabar con esto. Firmado: R. |

**[Tras la noche 9 · R. · última transmisión, 1590 kHz]** (escena `after9`, página 0)
| Archivo | | Frase |
|---|---|---|
| `voice/i_after9_0_0` | ✔ | «Esta noche vienen los tres a la vez. Y él va a emitir por todos los altavoces, como en el 83.» |
| `voice/i_after9_0_1` | ✔ | «Busca los aplausos en el dial. Se mueven, nunca se quedan quietos. Cuando los tengas, PURGA: invierte su fase.» |
| `voice/i_after9_0_2` | ✔ | «Van a corromper la emisora entera. Los paneles. Las cámaras. Tu cabeza. No dejes que llegue al cien.» |
| `voice/i_after9_0_3` | ✔ | «Si llegas a las seis... sal como puedas. Y cuéntalo. Que todo el mundo sepa lo que son.» |

**[Noche 10 · CINTA DE R.]** (id `briefing_n10`)
| Archivo | | Frase |
|---|---|---|
| `voice/briefing_n10_0` | ✔ | Última noche. Si oyes esto, el transmisor ya se ha encendido solo. |
| `voice/briefing_n10_1` | ✔ | La señal va a intentar emitir a través de ti. Su corrupción sube sin parar. |
| `voice/briefing_n10_2` | ✔ | Búscala en el dial, porque se mueve, y pulsa PURGAR para invertir su fase. Una y otra vez. |
| `voice/briefing_n10_3` | ✔ | Cuanto más alta esté la corrupción, más fallará la oficina: los botones de las puertas se cambian y las cámaras se cortan. |
| `voice/briefing_n10_4` | ✔ | Aguanta hasta las seis. Y pase lo que pase, no me busques. Firmado: R. |

## 3. Llamadas en directo por la radio (1590 kHz)

**[Noche 6]** (id `r_n6`)
| Archivo | | Frase |
|---|---|---|
| `voice/r_n6_0` | ✔ | Sobreviviste al directo. Nadie lo había hecho. |
| `voice/r_n6_1` | ✔ | Escucha: el Coro odia que no la miren. Si oyes pasos corriendo por el oeste, enciende la luz de esa puerta. Cuando se vaya cantando, sintonízala antes de que llegue al generador. |
| `voice/r_n6_2` | ✔ | Y otra cosa: si una voz te pide que abras una puerta, no es la mía. Yo nunca te lo pediría. Yo solo hablo en 1590. |
| `voice/r_n6_c0_0` | ✔ | (Opción «¿Qué pasó en el 83?») Él dijo que solo había ampliado al personal. Luego, en 1610, todos los altavoces repitieron los mismos aplausos durante más de una hora. |
| `voice/r_n6_c0_1` | ✔ | Cuando por fin callaron, en el auditorio ya no quedaba público. Y ellos estaban otra vez en su sitio. |
| — | — | (Opción «(Cortar)»: sin respuesta) |

**[Noche 9]** (id `r_n9`)
| Archivo | | Frase |
|---|---|---|
| `voice/r_n9_0` | ✔ | Mañana es la última noche. La señal vuelve cada noviembre... y mañana será más fuerte que nunca. |
| `voice/r_n9_1` | ✔ | Cuando el transmisor se encienda solo, la señal va a intentar emitir a través de ti. |
| `voice/r_n9_2` | ✔ | Búscala en el dial y pulsa PURGAR. Invierte su fase. Una y otra vez, hasta las seis. |
| `voice/r_n9_c0_0` | ✔ | (Opción «¿Y si falla?») Entonces mañana el nuevo locutor serás tú. Y nadie sabrá que estuviste aquí. |
| `voice/r_n9_c1_0` | ✔ | (Opción «Lo haré.») Buena suerte. Y si esa otra voz te ofrece un camino, no lo sigas. No me busques. |

## 4. Noche 3 · el archivo

Grabaciones (un archivo por grabación, con todas sus frases seguidas):
| Archivo | | Contenido |
|---|---|---|
| `cintas/r_1983` | ✘ | **R · Inauguración, 1980.** «Buenas noches, León. Aquí Radio Kilohercio, mil treinta de onda media.» / «Esta emisora la hemos levantado con las manos, con válvulas y con mucha paciencia.» / «Y esta noche os presento a alguien muy especial... nuestro Locutor.» / (Aplausos. Demasiados aplausos para una sala tan pequeña.) |
| `cintas/r_ensayo` | ✘ | **R · Ensayo con el Locutor.** R: «Otra vez. Sonríe al terminar la frase.» / Locutor: «¿Me recordarán?» / R: «Si lo haces bien, sí.» / Locutor: «Entonces lo haré perfecto. Lo haré para siempre.» / (Clic. Silencio largo. Alguien respira cerca del micrófono.) |
| `cintas/r_coro` | ✘ | **R · Sobre el Coro.** «Eran mi gente: Alonso, Prieto y Cubero. Los mejores oídos de la provincia.» / «No los busqué para esto. Entraron en el estudio cuando no debían.» / «Ahora cantan juntos. Creo que es lo único que les calma.» / «Si alguna vez los ves abrir la cortina... no les tengas miedo. Ilumínalos. Quieren que los miren.» |
| `cintas/r_irene` | ✘ | **R · Irene.** «Irene cantaba la sintonía del programa infantil.» / «Su madre vino a buscarla esa noche y no la encontró.» / «Lo que hay dentro de la mascota... no puedo decirlo por la radio.» / (Se oye una caja de música. R apaga la grabadora.) |
| `cintas/r_mikel` | ✘ | **R · Para Mikel, 1991.** «Mikel. Si estás oyendo esto, ya has abierto la caja. El walkie es para ti.» / «No les hables por el walkie más de lo necesario. Escuchan. Siempre escuchan.» / «Bajo el escenario hay una puerta. Si algún día la encuentras... no la abras.» / «Llega vivo a las seis. Te necesito vivo.» |

Solo texto:
- **Nota de R**: «Si estás leyendo esto, ya sabes que no estás solo ahí dentro. El Coro se esconde tras la cortina del almacén. Cuando oigas correrse la cortina, mira: de sus tres cabezas, solo una tiene los ojos blancos. Mantén la luz sobre ella y volverá a cantar para sí mismo. Si te quedas iluminando otra cabeza, o tardas, se acabará la canción para ti. El Locutor no entra por la fuerza: espera en la puerta y habla. Búscale en el walkie y devuélvele su voz. Se marcha. — R.»
- **Tapa de la caja**: «Léelo todo. Escúchalo todo. Y no sueltes el walkie.»
- **Recibo de joyería, a lápiz**: «Para I. Después del directo, iré a buscarla. Cuando todo salga bien.»

## 5. Final bueno («El sótano») (escena `ending_good`, página 0)

| Archivo | | Frase |
|---|---|---|
| `voice/i_ending_good_0_2` | ✔ | «...No. No bajes. Te lo pido por favor, Mikel. No bajes.» |
| — | — | (En el sótano, solo texto) «Te dije que no bajaras.» |

## 6. La «otra voz» que imita a R (NO es R; nunca suena en 1590)

**[Tras la noche 3 · SEÑAL SIN IDENTIFICAR, 1610 kHz]** (escena `after3`, página 1)
| Archivo | | Frase |
|---|---|---|
| `voice/i_after3_1_2` | ✔ | «Mikel... soy yo. Ya sé que esta no es mi frecuencia. Aquí se me oye mejor.» |
| `voice/i_after3_1_3` | ✔ | «No hagas caso a lo que oigas en 1590 esta noche. Yo puedo sacarte de ahí.» |

**[Noche 4 · 1570 kHz, «¿R.?»]** (id `anonimo_n4`)
| Archivo | | Frase |
|---|---|---|
| `voice/anonimo_n4_0` | ✔ | Si me oyes... no te fíes de ninguna voz de esta emisora. Ni siquiera de la mía. |
| `voice/anonimo_n4_1` | ✔ | Soy yo. El que te llamó por el anuncio. El que te deja las cintas. |
| `voice/anonimo_n4_2` | ✔ | He desviado algo de corriente del transmisor a tu generador. Aguanta. |
| `voice/anonimo_n4_c0_0` | ✔ | («¿Quién eres?») Me llamaban R. Fundé esta emisora. Construí lo que ahora te persigue. |
| `voice/anonimo_n4_c0_1` | ✔ | Estaba aquí la noche del directo, cuando el público dejó de aplaudir... y los altavoces siguieron aplaudiendo solos. Recuerda bien mi voz. Hay quien sabe imitarla. |
| `voice/anonimo_n4_c1_0` | ✔ | («Gracias.») No me des las gracias. Solo aguanta. Hay cosas de esta casa que él no te va a contar. Yo sí. Pronto. |

**[Noche 7 · 1580 kHz, «¿R.?»]** (id `fantasma_n7`)
| Archivo | | Frase |
|---|---|---|
| `voice/fantasma_n7_0` | ✔ | Soy yo, R. Escúchame bien, que no hay tiempo. |
| `voice/fantasma_n7_1` | ✔ | La persiana izquierda tiene un cortocircuito. Está cargada. Si sigue bajada, la oficina entera va a arder contigo dentro. |
| `voice/fantasma_n7_2` | ✔ | Ábrela. Ahora. Confía en mí... como has confiado en mis cintas. |
| `voice/fantasma_n7_c0_0` | ✔ | («Abrir la puerta izquierda») Gracias, oyente. Ya voy. |
| `voice/fantasma_n7_c1_0` | ✔ | («Tú no eres R.») ...Chico listo. ¿Seguro? Quizá soy más él que él mismo. |

## Notas

- «Rafael» no es el verdadero nombre de R. (fran, 02-12): no debe salir en ningún texto. Se ha quitado de la noche 3 (cinta del ensayo y walkie del Locutor, que ahora dice «Tu jefe también se escondía…»).
- Propuesta de mejoras del guion (02-12): https://claude.ai/artifact/FdEMcpqVKZxSuZ77qMJsGH
- Voces ya grabadas que no cuadran con la historia canónica (regrabar con el mismo nombre): `briefing_n3_4` y `_5` tratan al Coro en femenino; `r_n6_1` dice «que no la miren / sintonízala»; `r_n9_0` dice «cada noviembre»; `i_after4_0_0` dice «No se ha perdido ni uno».
- Las grabaciones del archivo (`cintas/…`) no existen todavía: hay que crear la carpeta `Resources/Audio/cintas/`.
