// A synthetic Portu export of one portfolio: a deposit and a buy of a fund no price source carries.
export function portuExport(portfolio: string): Buffer {
  const rows = [
    'Datum;Název;Typ;Symbol;ISIN;Kusy / Pozice;Popis;Cena;Hodnota;Měna;Srážková daň;Hrubá výše dividendy',
    `05.01.2026;${portfolio};Vklad z bankovního účtu;;;;;;10 000,00;CZK;;`,
    `06.01.2026;${portfolio};Nákup – XYZ CP – 20 kusů;XYZ CP;CZ0000000001;20,0000;;400,0000;-8 000,00;CZK;;`,
  ];
  return Buffer.from('﻿' + rows.join('\r\n') + '\r\n', 'utf8');
}
