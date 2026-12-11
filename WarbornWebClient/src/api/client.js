import { API_BASE, API_TIMEOUT_MS } from "../config/env"

export const UNAUTHORIZED_EVENT = "warborn:unauthorized"

export class ApiError extends Error {
    constructor(message, { status = 0, body = null, code = "HTTP" } = {}) {
        super(message)
        this.name = "ApiError"
        this.status = status
        this.body = body
        this.code = code
    }
}

export const buildQuery = (params = {}) => {
    const search = new URLSearchParams()

    Object.entries(params).forEach(([key, value]) => {
        if (value !== undefined && value !== null && value !== "") {
            search.set(key, String(value))
        }
    })

    const query = search.toString()
    return query ? `?${query}` : ""
}

const buildUrl = (path) => {
    if (/^https?:\/\//i.test(path)) {
        return path
    }

    return `${API_BASE}${path.startsWith("/") ? path : `/${path}`}`
}

const extractMessage = (body, status) => {
    if (!body) {
        return `Request failed with status ${status}.`
    }

    if (typeof body === "string") {
        return body
    }

    if (body.errors && typeof body.errors === "object") {
        const messages = Object.values(body.errors)
            .flat()
            .filter((message) => typeof message === "string" && message.trim())

        if (messages.length > 0) {
            return messages.join(" ")
        }
    }

    if (typeof body.detail === "string" && body.detail.trim()) {
        return body.detail
    }

    if (typeof body.message === "string" && body.message.trim()) {
        return body.message
    }

    if (typeof body.title === "string" && body.title.trim()) {
        return body.title
    }

    return `Request failed with status ${status}.`
}

export const request = async (path, {
    method = "GET",
    body,
    token,
    signal,
    headers = {},
    timeoutMs = API_TIMEOUT_MS,
} = {}) => {
    const controller = new AbortController()
    let timedOut = false

    const timeoutId = setTimeout(() => {
        timedOut = true
        controller.abort()
    }, timeoutMs)

    const abortFromCaller = () => controller.abort(signal?.reason)

    if (signal) {
        if (signal.aborted) {
            controller.abort(signal.reason)
        } else {
            signal.addEventListener("abort", abortFromCaller, { once: true })
        }
    }

    const requestHeaders = {
        Accept: "application/json",
        ...headers,
    }

    let payload

    if (body !== undefined && body !== null) {
        requestHeaders["Content-Type"] = "application/json"
        payload = JSON.stringify(body)
    }

    if (token) {
        requestHeaders.Authorization = `Bearer ${token}`
    }

    try {
        const response = await fetch(buildUrl(path), {
            method,
            headers: requestHeaders,
            body: payload,
            signal: controller.signal,
        })

        const contentType = response.headers.get("content-type") || ""
        const hasBody = response.status !== 204 && response.status !== 205
        let data = null

        if (hasBody) {
            if (contentType.includes("application/json") || contentType.includes("+json")) {
                data = await response.json().catch(() => null)
            } else {
                const text = await response.text()
                data = text || null
            }
        }

        if (!response.ok) {
            if (response.status === 401 && token && typeof window !== "undefined") {
                window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
            }

            throw new ApiError(extractMessage(data, response.status), {
                status: response.status,
                body: data,
            })
        }

        return data
    } catch (error) {
        if (signal?.aborted) {
            throw error
        }

        if (timedOut) {
            throw new ApiError("The request timed out. Please try again.", {
                code: "TIMEOUT",
            })
        }

        if (error?.name === "AbortError") {
            throw error
        }

        if (error instanceof ApiError) {
            throw error
        }

        throw new ApiError("Network error. Please check your connection and try again.", {
            code: "NETWORK",
        })
    } finally {
        clearTimeout(timeoutId)

        if (signal) {
            signal.removeEventListener("abort", abortFromCaller)
        }
    }
}
