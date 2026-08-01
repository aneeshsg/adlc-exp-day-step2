export type ConversionRequestDto = {
  amount: number
  fromCurrency: string
  toCurrency: string
}

export type ConversionResponseDto = {
  auditId: string
  originalAmount: number
  fromCurrency: string
  toCurrency: string
  convertedAmount: number
  appliedRate: number
  providerDate: string | null
  executionTimestamp: string
}

export type ProblemDetailsDto = {
  title?: string
  status?: number
  detail?: string
}

function getApiBaseUrl() {
  // Value is injected into index.html by docker-entrypoint.sh.
  // If the placeholder wasn't replaced, this will still be "__VITE_API_URL__".
  const raw = window.__VITE_API_URL__
  if (!raw || raw === '__VITE_API_URL__') return ''
  return raw
}

export async function postConversion(
  req: ConversionRequestDto
): Promise<ConversionResponseDto> {
  const base = getApiBaseUrl()
  const res = await fetch(`${base}/api/conversions`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(req)
  })

  if (!res.ok) {
    const p: ProblemDetailsDto = await res.json().catch(() => ({} as ProblemDetailsDto))
    throw new Error(p.detail || p.title || `Request failed (${res.status})`)
  }

  return (await res.json()) as ConversionResponseDto
}

export async function getConversion(auditId: string): Promise<ConversionResponseDto> {
  const base = getApiBaseUrl()
  const res = await fetch(`${base}/api/conversions/${encodeURIComponent(auditId)}`)
  if (!res.ok) {
    const p: ProblemDetailsDto = await res.json().catch(() => ({} as ProblemDetailsDto))
    throw new Error(p.detail || p.title || `Request failed (${res.status})`)
  }
  return (await res.json()) as ConversionResponseDto
}
