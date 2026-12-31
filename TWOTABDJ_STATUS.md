# TwoTabDJ 0.9.1 — stanje razvoja, 31.12.2026.

Program nije završen kao potpuno proveren YouTube DJ proizvod. Windows EXE je izgrađen i prošao je lokalne testove u stvarnom Chrome-u; nova verzija nije proverena do kraja sa reprodukcijom na YouTube-u.

## Ugrađeno

- Ručni pult i Auto DJ sa izričitim POČNI; priprema obe kartice pre pokretanja automatike. Limit od 2:30 je uklonjen.
- Obeleženi izlaz i ulaz u trake, odbrojavanje do prelaza i prikaz izabrane kombinacije obrade.
- Izbor prelaza iz izmerenog tempa, faze, procene tonaliteta, energije i spektra: usklađivanje bliskih tempa, smena basa, EQ, filter, eho, reverb i kontrola glasnoće.
- Lista YouTube linkova, istorija pušteno/nepušteno, priprema naredne stavke u oslobođenoj kartici i izričit nastavak autopilota posle ručnog preuzimanja.
- Opcija postepenog vraćanja sledeće, malo brže trake na njen izvorni tempo posle usklađenog prelaza, sa očuvanjem visine tona.
- Lokalni fajlovi: analiza cele trake do 30 minuta i poređenje izmerenih delova obe trake; postojeći scratch, razdvajanje vokala/instrumentala, snimanje i MIDI.
- Lokalna priprema promene tonaliteta ±1 poluton i četvorodobnog ritmičkog isečka. Ovo su ručni alati, nisu automatsko komponovanje prelaza iz YouTube pesama.

## Provereno

Funkcionalni kod: 873277cad68b641e62179123bf9e7cfe9ae34d4e.
Windows provera: https://github.com/f2608048/beat-plus-one-legal/actions/runs/52983486674

Svih pet grupa je prošlo: fajlovi (53 provere), studio (31), pult (110), prelazi i red pesama (145), priprema/reklame/ponovljeni prelazi (57). Neke provere planera se ponavljaju u dve grupe; zbir nije broj nezavisnih testova celog programa.

Potvrđeno je šest uzastopnih automatskih prelaza u završnoj grupi. Za probni signal, 33 uzorka odstupanja medijskih pozicija imaju medijanu 10,652 ms i maksimum 34,820 ms. Prag medijane manji od 35 ms nije ublažen. To je merenje pozicija plejera usklađenih na isti trenutak, a ne snimak zvuka sa zvučnika.

Testovi koriste generisane nemuzičke impulse/šum, izolovane test-tonove i originalni sintetizovani govor. Reklame su simulirane promenama stanja testne stranice. Ranija neuspešna provera sa medijanom 43,519 ms sačuvana je uz završni prolaz radi poređenja.

## Još nije ispunjeno

- Analiza cele YouTube trake unapred: analizira se samo stvarno uzorkovani deo. Sam link ne daje programskom planeru strukturu neodsviranog dela.
- Potpuno optimalan raspored nepoznatih pesama: neanalizirane stavke ostaju po unetom redosledu; opciono preraspoređivanje koristi postojeća stvarna merenja.
- Automatsko umetanje promene tonaliteta, scratch-a, stemova i generisanog ritmičkog isečka u planirani prelaz.
- Pouzdano prepoznavanje refrena, strofa, vokalnih rečenica i reakcije publike.
- Provera nove verzije sa stvarnim YouTube prijavljivanjem, reklamama i reprodukcijom. Prethodna Windows provera verzije 0.9.0 na nemuzičkom videu zaustavljena je zahtevom YouTube-a za prijavu i nije napravila nijedan prelaz.
- Ugrađene kartice u samom prozoru: postojeća arhitektura koristi dve obične Chrome/Edge kartice koje otvara i kontroliše program. Nisu potrebni ekstenzija ni Developer Mode.

Novi EXE nije objavljen kao završeno, YouTube-provereno izdanje. Automatska javna objava je isključena. Izvorni kod i provere sačuvani su za nastavak razvoja; ovaj paket nije instalacioni EXE.
