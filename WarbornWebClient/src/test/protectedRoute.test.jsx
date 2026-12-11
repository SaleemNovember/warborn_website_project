import { render, screen } from "@testing-library/react"
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom"
import { beforeEach, describe, expect, it, vi } from "vitest"
import ProtectedRoute from "../app/ProtectedRoute"

const authState = vi.hoisted(() => ({ isLoggedIn: false }))

vi.mock("../context/AuthContext", () => ({
    useAuth: () => ({ isLoggedIn: authState.isLoggedIn }),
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

const renderRoute = () => {
    return render(
        <MemoryRouter initialEntries={["/clan/manage"]}>
            <Routes>
                <Route path="/" element={<><p>Home probe</p><LocationProbe /></>} />
                <Route
                    path="/clan/manage"
                    element={<ProtectedRoute><p>Manage probe</p></ProtectedRoute>}
                />
            </Routes>
        </MemoryRouter>
    )
}

describe("ProtectedRoute", () => {
    beforeEach(() => {
        authState.isLoggedIn = false
    })

    it("redirects anonymous visitors to the login form and preserves the return path", () => {
        renderRoute()

        expect(screen.getByText("Home probe")).toBeInTheDocument()
        expect(screen.queryByText("Manage probe")).not.toBeInTheDocument()
        expect(screen.getByTestId("location")).toHaveTextContent("/#login-section|/clan/manage")
    })

    it("renders the protected content for an authenticated session", () => {
        authState.isLoggedIn = true
        renderRoute()

        expect(screen.getByText("Manage probe")).toBeInTheDocument()
        expect(screen.queryByText("Home probe")).not.toBeInTheDocument()
    })
})
