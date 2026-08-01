import ConversionApp from './features/currency-conversion/ConversionApp'

export default function App() {
  return (
    <div className="wrap">
      <div className="title">
        <h1>Real-Time Currency Conversion & Audit Trail</h1>
        <div className="sub">Converted amounts are persisted with an execution timestamp for compliance.</div>
      </div>
      <ConversionApp />
    </div>
  )
}
