import { act, render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter, useLocation } from "react-router-dom"
import { beforeEach, describe, expect, it, vi } from "vitest"
import { UNAUTHORIZED_EVENT } from "../api/client"
import { AuthProvider, useAuth } from "../context/AuthContext"
import { authApi } from "../api/auth"

vi.mock("../api/auth", () => ({
    authApi: {
        me: vi.fn(),
        login: vi.fn(),
        register: vi.fn(),
        deleteAccount: vi.fn(),
    },
}))

const LocationProbe = () => {
    const location = useLocation()

    return (
        <output data-testid="location">
            {location.pathname}
            {location.hash}|{location.state?.from ?? ""}
        </output>
    )
}

const SessionProbe = () => {
    const { token, user, isLoggedIn, login, logout } = useAuth()

    return (
        <div>
            <span data-testid="token">{token ?? "none"}</span>
            <span data-testid="user">{user?.name ?? "none"}</span>
            <span data-testid="logged-in">{String(isLoggedIn)}</span>
            <button type="button" onClick={() => login("fresh-token", { name: "Bob" })}>
                Log in probe
            </button>
            <button type="button" onClick={() => logout()}>
                Log out probe
            </button>
            <button type="button" onClick={() => logout({ redirect: true })}>
                Expire probe
            </button>
        </div>
    )
}

const renderProvider = (initialEntry = "/") => {
    return render(
        <MemoryRouter initialEntries={[initialEntry]}>
            <AuthProvider>
                <LocationProbe />
                <SessionProbe />
            </AuthProvider>
        </MemoryRouter>
    )
}

describe("AuthProvider", () => {
    beforeEach(() => {
        authApi.me.mockResolvedValue({
            name: "Alice",
            duelRank: "Unranked",
            clanId: null,
            clanName: null,
            clanRole: "",
        })
    })

    it("restores a stored session and refreshes the profile", async () => {
        localStorage.setItem("token", "stored-token")
        localStorage.setItem("user", JSON.stringify({ name: "Alice" }))
        authApi.me.mockResolvedValue({ name: "Alice", clanId: null })

        renderProvider()

        expect(screen.getByTestId("token")).toHaveTextContent("stored-token")
        expect(screen.getByTestId("logged-in")).toHaveTextContent("true")

        await waitFor(() => {
            expect(authApi.me).toHaveBeenCalledWith("stored-token", expect.objectContaining({
                signal: expect.any(AbortSignal),
            }))
        })
    })

    it("discards corrupt stored user data without crashing", () => {
        localStorage.setItem("token", "stored-token")
        localStorage.setItem("user", "{not-json")

        renderProvider()

        expect(screen.getByTestId("user")).toHaveTextContent("none")
        expect(localStorage.getItem("user")).toBeNull()
    })

    it("persists and exposes a login", async () => {
        authApi.me.mockResolvedValue({ name: "Bob" })

        const user = userEvent.setup()
        renderProvider()

        await user.click(screen.getByRole("button", { name: "Log in probe" }))

        expect(screen.getByTestId("token")).toHaveTextContent("fresh-token")
        expect(screen.getByTestId("user")).toHaveTextContent("Bob")
        expect(localStorage.getItem("token")).toBe("fresh-token")
        expect(JSON.parse(localStorage.getItem("user"))).toEqual({ name: "Bob" })
    })

    it("clears storage and state on logout", async () => {
        localStorage.setItem("token", "stored-token")
        localStorage.setItem("user", JSON.stringify({ name: "Alice" }))
        authApi.me.mockResolvedValue({ name: "Alice" })

        const user = userEvent.setup()
        renderProvider()

        await user.click(screen.getByRole("button", { name: "Log out probe" }))

        expect(screen.getByTestId("token")).toHaveTextContent("none")
        expect(screen.getByTestId("user")).toHaveTextContent("none")
        expect(localStorage.getItem("token")).toBeNull()
        expect(localStorage.getItem("user")).toBeNull()
    })

    it("logs out once and redirects to the login form on an unauthorized event", async () => {
        localStorage.setItem("token", "stored-token")
        localStorage.setItem("user", JSON.stringify({ name: "Alice" }))
        authApi.me.mockResolvedValue({ name: "Alice" })

        renderProvider("/clan?tab=roster")

        await waitFor(() => {
            expect(screen.getByTestId("logged-in")).toHaveTextContent("true")
        })

        act(() => {
            window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
            window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
        })

        await waitFor(() => {
            expect(screen.getByTestId("location")).toHaveTextContent("/#login-section|/clan?tab=roster")
        })

        expect(screen.getByTestId("token")).toHaveTextContent("none")
        expect(localStorage.getItem("token")).toBeNull()
    })
})
