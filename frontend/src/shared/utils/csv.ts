// Minimal CSV for imports and exports: quoted fields ("" escapes a quote), commas and new lines inside quotes,
// a UTF-8 BOM on export so Excel reads Arabic correctly.
export function parseCsv(text: string): string[][] {
  const rows: string[][] = []
  let row: string[] = []
  let field = ''
  let quoted = false
  const input = text.replace(/^\uFEFF/, '')
  for (let i = 0; i < input.length; i++) {
    const c = input[i]
    if (quoted) {
      if (c === '"' && input[i + 1] === '"') { field += '"'; i++ }
      else if (c === '"') quoted = false
      else field += c
    } else if (c === '"') quoted = true
    else if (c === ',') { row.push(field); field = '' }
    else if (c === '\n' || c === '\r') {
      if (c === '\r' && input[i + 1] === '\n') i++
      row.push(field); field = ''
      if (row.some((v) => v.trim() !== '')) rows.push(row)
      row = []
    } else field += c
  }
  row.push(field)
  if (row.some((v) => v.trim() !== '')) rows.push(row)
  return rows
}

/** A CSV file (with BOM); cells starting with = + - @ get an apostrophe so spreadsheets don't run them as formulas. */
export function toCsv(rows: string[][]): Blob {
  const safe = (v: string) => (/^[=+\-@]/.test(v) ? `'${v}` : v)
  const text = rows.map((r) => r.map((v) => `"${safe(v).replaceAll('"', '""')}"`).join(',')).join('\r\n')
  return new Blob(['\uFEFF' + text], { type: 'text/csv;charset=utf-8' })
}

export function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob)
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = fileName
  anchor.click()
  URL.revokeObjectURL(url)
}
