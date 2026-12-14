
let a = process.argv.slice(2), r = "";

if (a.length) {
  let s = a.reduce((x, y) => x.length < y.length ? x : y);
  for (let i = 0; i < s.length; i++)
    for (let j = i + r.length + 1; j <= s.length; j++) {
      let t = s.slice(i, j);
      if (a.every(x => x.includes(t))) r = t;
    }
}

console.log(r);
