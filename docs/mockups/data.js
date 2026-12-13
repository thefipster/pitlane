// Shared sample data for all Pitlane mockups (fictional cars, de-DE formatting, EUR).
window.PL = (() => {
  const cats = {
    purchase:    { name: 'Purchase' },
    fuel:        { name: 'Fuel / Charging' },
    insurance:   { name: 'Insurance' },
    tax:         { name: 'Tax' },
    repair:      { name: 'Repair' },
    maintenance: { name: 'Maintenance' },
    inspection:  { name: 'Inspection' },
    other:       { name: 'Other' },
  };

  const cars = [
    { id: 1, name: 'Golf', make: 'Volkswagen', model: 'Golf VII 1.4 TSI', year: 2016, plate: 'M GT 4821',
      fuel: 'Petrol', total: 24318.72, thisYear: 3124.80, odo: 87412, nextDue: '2028-09', entries: 214, since: '2021-03-14' },
    { id: 2, name: 'Zoe', make: 'Renault', model: 'Zoe R110', year: 2020, plate: 'M EZ 220E',
      fuel: 'Electric', total: 21940.00, thisYear: 1102.35, odo: 41208, nextDue: '2027-05', entries: 96, since: '2022-08-02' },
    { id: 3, name: 'Fiesta', make: 'Ford', model: 'Fiesta 1.25', year: 2009, plate: 'M FX 117',
      fuel: 'Petrol', total: 6810.40, thisYear: 0, odo: 148220, archived: true, sold: '2021-03-20', salePrice: 1900, entries: 141, since: '2014-06-01' },
  ];

  // Golf timeline, Sep–Dec 2026 (newest first)
  const entries = [
    { id: 311, date: '2026-12-08', cat: 'fuel', title: 'Full tank', amount: 74.21, odo: 87412, qty: 41.46, full: true },
    { id: 309, date: '2026-11-27', cat: 'fuel', title: 'Top-up', amount: 30.00, odo: 87020, qty: 16.85, full: false },
    { id: 308, date: '2026-11-14', cat: 'maintenance', title: 'Winter tyres fitted', amount: 45.00, odo: 86940, att: 1 },
    { id: 306, date: '2026-11-02', cat: 'fuel', title: 'Full tank', amount: 71.08, odo: 86701, qty: 40.38, full: true },
    { id: 305, date: '2026-10-21', cat: 'other', title: 'No-claims refund', amount: -45.58, att: 1 },
    { id: 303, date: '2026-10-15', cat: 'fuel', title: 'Full tank', amount: 68.94, odo: 86188, qty: 39.62, full: true },
    { id: 301, date: '2026-09-26', cat: 'inspection', title: 'Partial re-inspection, passed', amount: 27.90, odo: 85990, follows: 298, att: 1, next: '2028-09' },
    { id: 300, date: '2026-09-24', cat: 'fuel', title: 'Full tank', amount: 70.12, odo: 85961, qty: 40.31, full: true },
    { id: 298, date: '2026-09-19', cat: 'repair', title: 'Front brake discs and pads', amount: 412.80, odo: 85944, follows: 296, att: 2 },
    { id: 296, date: '2026-09-12', cat: 'inspection', title: 'Main inspection, failed on brakes', amount: 138.50, odo: 85902, att: 1 },
  ];

  const byCategory = [
    ['purchase', 12900.00], ['fuel', 6204.30], ['insurance', 2849.20], ['repair', 1235.90],
    ['tax', 490.00], ['maintenance', 418.50], ['inspection', 266.40], ['other', -45.58],
  ];
  const byYear = [[2021, 14502.00], [2022, 1802.40], [2023, 1640.10], [2024, 1512.90], [2025, 1736.52], [2026, 3124.80]];
  const byMonth2026 = [702, 118, 96, 201, 134, 341, 152, 127, 731, 148, 162, 212.8];
  const fuelPrice = [1.74, 1.79, 1.82, 1.77, 1.71, 1.69, 1.73, 1.78, 1.81, 1.76, 1.72, 1.68, 1.66, 1.71, 1.75, 1.79, 1.74, 1.70, 1.69, 1.72, 1.77, 1.79];
  const consumption = [6.8, 6.4, 7.1, 6.2, 6.0, 6.5, 6.9, 6.3, 6.1, 6.6, 7.2, 6.4];

  const stats = {
    total: 24318.72, net: 24318.72, runningPerMonth: 165.49, months: 69,
    perKm: 0.53, distance: 45462, consumption: 6.4, fuelNow: 1.79, fuelMin: 1.66, fuelMax: 1.82,
  };

  const eur = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR' });
  const eur0 = new Intl.NumberFormat('de-DE', { style: 'currency', currency: 'EUR', maximumFractionDigits: 0 });
  const num = (n, d = 0) => new Intl.NumberFormat('de-DE', { minimumFractionDigits: d, maximumFractionDigits: d }).format(n);
  const date = s => { const [y, m, d] = s.split('-'); return `${d}.${m}.${y}`; };
  const day = s => s.split('-')[2];
  const monthName = s => new Date(+s.slice(0, 4), +s.slice(5, 7) - 1, 1).toLocaleString('en-GB', { month: 'long' });
  const monthShort = i => ['Jan','Feb','Mar','Apr','May','Jun','Jul','Aug','Sep','Oct','Nov','Dec'][i];
  const find = id => entries.find(e => e.id === id);

  // group entries by "yyyy-mm"
  const groups = () => {
    const g = [];
    for (const e of entries) {
      const k = e.date.slice(0, 7);
      let last = g[g.length - 1];
      if (!last || last.key !== k) g.push(last = { key: k, items: [] });
      last.items.push(e);
    }
    return g;
  };

  return { cats, cars, entries, byCategory, byYear, byMonth2026, fuelPrice, consumption, stats,
    eur: n => eur.format(n), eur0: n => eur0.format(n), num, date, day, monthName, monthShort, find, groups };
})();
