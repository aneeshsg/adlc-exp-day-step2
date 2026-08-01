import { useState } from 'react'
import { getConversion, postConversion } from '../../api/client'

export default function ConversionApp() {
  const [amount, setAmount] = useState<string>('100.00')
  const [fromCurrency, setFromCurrency] = useState<string>('USD')
  const [toCurrency, setToCurrency] = useState<string>('EUR')

  const [submitting, setSubmitting] = useState(false)
  const [lookupSubmitting, setLookupSubmitting] = useState(false)

  const [error, setError] = useState<string | null>(null)
  const [ok, setOk] = useState<string | null>(null)

  const [result, setResult] = useState<any>(null)
  const [auditId, setAuditId] = useState<string>('')

  async function handleConvert() {
    setError(null)
    setOk(null)
    setResult(null)

    const amt = Number(amount)
    if (!Number.isFinite(amt)) {
      setError('Amount must be a number')
      return
    }

    setSubmitting(true)
    try {
      const r = await postConversion({
        amount: amt,
        fromCurrency: fromCurrency.trim().toUpperCase(),
        toCurrency: toCurrency.trim().toUpperCase()
      })
      setResult(r)
      setAuditId(r.auditId)
      setOk('Conversion stored and ready for audit retrieval.')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Conversion failed')
    } finally {
      setSubmitting(false)
    }
  }

  async function handleLookup() {
    setError(null)
    setOk(null)
    setResult(null)

    if (!auditId.trim()) {
      setError('Enter an audit record identifier')
      return
    }

    setLookupSubmitting(true)
    try {
      const r = await getConversion(auditId.trim())
      setResult(r)
      setOk('Audit record loaded.')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Lookup failed')
    } finally {
      setLookupSubmitting(false)
    }
  }

  return (
    <div className="grid">
      <section className="panel">
        <h2>Real-Time Conversion</h2>
        <div className="row">
          <div className="field">
            <label>Amount</label>
            <input value={amount} onChange={(e) => setAmount(e.target.value)} inputMode="decimal" />
          </div>
          <div className="field">
            <label>From Currency (ISO-3)</label>
            <input value={fromCurrency} onChange={(e) => setFromCurrency(e.target.value)} />
          </div>
          <div className="field">
            <label>To Currency (ISO-3)</label>
            <input value={toCurrency} onChange={(e) => setToCurrency(e.target.value)} />
          </div>
        </div>
        <div className="btnRow">
          <button className="primary" onClick={handleConvert} disabled={submitting}>
            {submitting ? 'Converting…' : 'Convert & Store Audit'}
          </button>
          <button
            onClick={() => {
              setAmount('');
              setFromCurrency('');
              setToCurrency('');
              setResult(null)
              setError(null)
              setOk(null)
            }}
            disabled={submitting || lookupSubmitting}
          >
            Clear
          </button>
        </div>

        {(error || ok) && <div className={error ? 'error' : 'ok'}>{error || ok}</div>}

        {result && (
          <div className="result">
            <div className="kv">
              <div className="k">Audit ID</div>
              <div className="v">{result.auditId}</div>
              <div className="k">Original</div>
              <div className="v">
                {result.originalAmount} {result.fromCurrency}
              </div>
              <div className="k">Converted</div>
              <div className="v">
                {result.convertedAmount} {result.toCurrency}
              </div>
              <div className="k">Applied Rate</div>
              <div className="v">{result.appliedRate}</div>
              <div className="k">Provider Date</div>
              <div className="v">{result.providerDate ?? 'N/A'}</div>
              <div className="k">Backend Execution Timestamp</div>
              <div className="v">{result.executionTimestamp}</div>
            </div>
          </div>
        )}
      </section>

      <aside className="panel">
        <h2>Audit Lookup</h2>
        <div className="field">
          <label>Audit Record Identifier</label>
          <input value={auditId} onChange={(e) => setAuditId(e.target.value)} placeholder="e.g. 8b1d..." />
        </div>
        <div style={{ height: 12 }} />
        <div className="btnRow">
          <button className="primary" onClick={handleLookup} disabled={lookupSubmitting}>
            {lookupSubmitting ? 'Loading…' : 'Load Stored Conversion'}
          </button>
        </div>
        <div className="sub" style={{ marginTop: 12 }}>
          Retrieval is from Cosmos DB using the identifier returned by the conversion endpoint.
        </div>
      </aside>
    </div>
  )
}
