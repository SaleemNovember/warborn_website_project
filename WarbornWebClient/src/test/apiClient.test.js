import { afterEach, describe, expect, it, vi } from "vitest"
import { ApiError, UNAUTHORIZED_EVENT, buildQuery, request } from "../api/client"

const jsonResponse = ({ status = 200, body = null, contentType = "application/json" } = {}) => ({
    ok: status >= 200 && status < 300,
    status,
    headers: {
        get: () => contentType,
    },
    json: async () => body,
    text: async () => (typeof body === "string" ? body : JSON.stringify(body)),
})

afterEach(() => {
    vi.unstubAllGlobals()
})

describe("api client", () => {
    it("builds query strings and omits empty values", () => {
        expect(buildQuery({ page: 2, pageSize: 20, search: "", missing: null })).toBe("?page=2&pageSize=20")
        expect(buildQuery()).toBe("")
    })

    it("dispatches the unauthorized event for a token-bearing 401", async () => {
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({
            status: 401,
            body: { title: "Unauthorized" },
        })))

        const listener = vi.fn()
        window.addEventListener(UNAUTHORIZED_EVENT, listener)

        try {
            await expect(request("/auth/me", { token: "expired-token" }))
                .rejects.toBeInstanceOf(ApiError)

            expect(listener).toHaveBeenCalledTimes(1)
        } finally {
            window.removeEventListener(UNAUTHORIZED_EVENT, listener)
        }
    })

    it("does not dispatch the unauthorized event when no token was sent", async () => {
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({
            status: 401,
            body: { title: "Unauthorized" },
        })))

        const listener = vi.fn()
        window.addEventListener(UNAUTHORIZED_EVENT, listener)

        try {
            await expect(request("/auth/login", { method: "POST" }))
                .rejects.toBeInstanceOf(ApiError)

            expect(listener).not.toHaveBeenCalled()
        } finally {
            window.removeEventListener(UNAUTHORIZED_EVENT, listener)
        }
    })

    it("extracts validation messages from ProblemDetails errors", async () => {
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({
            status: 400,
            body: {
                title: "One or more validation errors occurred.",
                errors: {
                    Password: ["Password must be at least 8 characters."],
                    Email: ["Email is required."],
                },
            },
        })))

        await expect(request("/auth/register", { method: "POST" }))
            .rejects.toThrow("Password must be at least 8 characters. Email is required.")
    })

    it("returns null for a 204 response", async () => {
        vi.stubGlobal("fetch", vi.fn().mockResolvedValue(jsonResponse({ status: 204 })))

        await expect(request("/clans/1/join", { method: "POST", token: "token" }))
            .resolves.toBeNull()
    })
})
