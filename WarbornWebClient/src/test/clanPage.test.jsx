import { render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter, useLocation } from "react-router-dom"
import { beforeEach, describe, expect, it, vi } from "vitest"
import Clan from "../pages/Clan"
import { clansApi } from "../api/clans"

const authState = vi.hoisted(() => ({
    isLoggedIn: true,
    token: "token",
    user: { clanId: null },
    refreshUser: vi.fn(),
}))

vi.mock("../context/AuthContext", () => ({
    useAuth: () => authState,
}))

vi.mock("../api/clans", () => ({
    clansApi: {
        list: vi.fn(),
        getMembers: vi.fn(),
        getJoinRequests: vi.fn(),
        create: vi.fn(),
        join: vi.fn(),
        leave: vi.fn(),
        disband: vi.fn(),
        acceptMember: vi.fn(),
        rejectMember: vi.fn(),
        kickMember: vi.fn(),
        transferLeadership: vi.fn(),
    },
}))

const clan = {
    id: 10,
    name: "Iron Wolves",
    clanRank: "Unranked",
    description: "A test clan",
    createAt: "2026-01-10T00:00:00Z",
}

const LocationProbe = () => {
    const location = useLocation()

    return (
        <output data-testid="location">
            {location.pathname}
            {location.hash}|{location.state?.from ?? ""}
        </output>
    )
}

const renderClan = () => {
    return render(
        <MemoryRouter initialEntries={["/clan"]}>
            <Clan />
            <LocationProbe />
        </MemoryRouter>
    )
}

describe("Clan page", () => {
    beforeEach(() => {
        authState.isLoggedIn = true
        authState.token = "token"
        authState.user = { clanId: null }
        authState.refreshUser = vi.fn().mockResolvedValue(null)
        clansApi.list.mockResolvedValue([clan])
        clansApi.getMembers.mockResolvedValue([
            { id: 1, name: "Alice", clanRole: "Leader" },
        ])
        clansApi.join.mockResolvedValue(null)
    })

    it("sends a join request and shows the pending state", async () => {
        const user = userEvent.setup()
        renderClan()

        await user.click(await screen.findByRole("button", { name: "Iron Wolves" }))

        expect(await screen.findByText("Alice")).toBeInTheDocument()
        expect(clansApi.getMembers).toHaveBeenCalledWith(10, expect.anything())

        await user.click(screen.getByRole("button", { name: "Send Join Request" }))

        expect(await screen.findByText("Join request sent. A clan leader will review it."))
            .toBeInTheDocument()
        expect(clansApi.join).toHaveBeenCalledWith("token", 10)
        expect(screen.getByRole("button", { name: "Join request pending" })).toBeDisabled()
        expect(authState.refreshUser).not.toHaveBeenCalled()
    })

    it("sends anonymous visitors to the login form instead of the API", async () => {
        authState.isLoggedIn = false
        authState.token = null
        authState.user = null

        const user = userEvent.setup()
        renderClan()

        await user.click(await screen.findByRole("button", { name: "Iron Wolves" }))
        await user.click(screen.getByRole("button", { name: "Log in to send a join request" }))

        await waitFor(() => {
            expect(screen.getByTestId("location")).toHaveTextContent("/#login-section|/clan")
        })
        expect(clansApi.join).not.toHaveBeenCalled()
    })

    it("surfaces a join error and refreshes a stale clan session", async () => {
        clansApi.join.mockRejectedValueOnce(new Error("You are already in a clan."))

        const user = userEvent.setup()
        renderClan()

        await user.click(await screen.findByRole("button", { name: "Iron Wolves" }))
        await user.click(screen.getByRole("button", { name: "Send Join Request" }))

        expect(await screen.findByRole("alert")).toHaveTextContent("You are already in a clan.")
        expect(authState.refreshUser).toHaveBeenCalledTimes(1)
    })
})
