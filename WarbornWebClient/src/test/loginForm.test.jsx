import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter, Route, Routes } from "react-router-dom"
import { beforeEach, describe, expect, it, vi } from "vitest"
import LoginForm from "../components/home/LoginForm"
import { AuthProvider } from "../context/AuthContext"
import { authApi } from "../api/auth"

vi.mock("../api/auth", () => ({
    authApi: {
        me: vi.fn(),
        login: vi.fn(),
        register: vi.fn(),
        deleteAccount: vi.fn(),
    },
}))

const renderLogin = (state = undefined) => {
    return render(
        <MemoryRouter initialEntries={[{ pathname: "/", state }]}>
            <AuthProvider>
                <Routes>
                    <Route path="/" element={<LoginForm />} />
                    <Route path="/clan" element={<p>Clan page</p>} />
                    <Route path="/register" element={<p>Register page</p>} />
                </Routes>
            </AuthProvider>
        </MemoryRouter>
    )
}

describe("LoginForm", () => {
    beforeEach(() => {
        authApi.me.mockResolvedValue({
            name: "Alice",
            duelRank: "Unranked",
            clanId: null,
            clanName: null,
            clanRole: "",
        })
    })

    it("shows accessible field errors and focuses the first invalid input", async () => {
        const user = userEvent.setup()
        renderLogin()

        await user.click(screen.getByRole("button", { name: "Login" }))

        expect(screen.getByText("Email is required.")).toHaveAttribute("role", "alert")
        expect(screen.getByText("Password is required.")).toHaveAttribute("role", "alert")
        expect(screen.getByLabelText("Email:")).toHaveAttribute("aria-invalid", "true")
        expect(screen.getByLabelText("Password:")).toHaveAttribute("aria-describedby", "login-password-error")
        expect(document.activeElement).toBe(screen.getByLabelText("Email:"))
        expect(authApi.login).not.toHaveBeenCalled()
    })

    it("logs in and returns to the requested route", async () => {
        authApi.login.mockResolvedValue({
            token: "login-token",
            name: "Alice",
            duelRank: "Unranked",
            clanId: null,
            clanName: null,
            clanRole: "",
        })

        const user = userEvent.setup()
        renderLogin({ from: "/clan" })

        await user.type(screen.getByLabelText("Email:"), "alice@example.test")
        await user.type(screen.getByLabelText("Password:"), "Password1!")
        await user.click(screen.getByRole("button", { name: "Login" }))

        expect(await screen.findByText("Clan page")).toBeInTheDocument()
        expect(authApi.login).toHaveBeenCalledWith({
            email: "alice@example.test",
            password: "Password1!",
        })
        expect(localStorage.getItem("token")).toBe("login-token")
        expect(JSON.parse(localStorage.getItem("user"))).toMatchObject({ name: "Alice" })
    })

    it("renders a login failure as an alert", async () => {
        authApi.login.mockRejectedValueOnce(new Error("Invalid email or password"))

        const user = userEvent.setup()
        renderLogin()

        await user.type(screen.getByLabelText("Email:"), "alice@example.test")
        await user.type(screen.getByLabelText("Password:"), "wrong-password")
        await user.click(screen.getByRole("button", { name: "Login" }))

        const alert = await screen.findByRole("alert")
        expect(alert).toHaveTextContent("Invalid email or password")
        expect(screen.getByRole("button", { name: "Login" })).toBeEnabled()
    })

    it("announces a successful registration and the forgot-password placeholder", async () => {
        const user = userEvent.setup()
        renderLogin({ registered: true })

        expect(screen.getByRole("status")).toHaveTextContent("Registration successful. Please log in.")

        const forgot = screen.getByRole("button", { name: "Forgot password?" })
        expect(forgot).toHaveAttribute("aria-expanded", "false")

        await user.click(forgot)

        expect(forgot).toHaveAttribute("aria-expanded", "true")
        expect(screen.getByText("Password reset is not available yet. Please contact an administrator."))
            .toBeInTheDocument()
    })

    it("navigates to the registration page", async () => {
        const user = userEvent.setup()
        renderLogin()

        await user.click(screen.getByRole("button", { name: "Register" }))

        expect(await screen.findByText("Register page")).toBeInTheDocument()
    })
})
