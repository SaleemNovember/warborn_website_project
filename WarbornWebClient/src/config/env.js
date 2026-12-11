const DEFAULT_API_BASE = "/api"
const DEFAULT_TIMEOUT_MS = 15000

const normalizeApiBase = (value) => {
    if (typeof value !== "string" || !value.trim()) {
        return DEFAULT_API_BASE
    }

    const trimmed = value.trim().replace(/\/+$/, "")

    if (!/^(https?:\/\/|\/)/i.test(trimmed)) {
        throw new Error("VITE_API_BASE must be an absolute URL or start with '/'.")
    }

    return trimmed
}

const normalizeTimeout = (value) => {
    const parsed = Number(value)

    if (!Number.isFinite(parsed) || parsed <= 0) {
        return DEFAULT_TIMEOUT_MS
    }

    return parsed
}

export const API_BASE = normalizeApiBase(import.meta.env.VITE_API_BASE)
export const API_TIMEOUT_MS = normalizeTimeout(import.meta.env.VITE_API_TIMEOUT_MS)
