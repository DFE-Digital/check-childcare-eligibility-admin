const workingFamilies = 'Childcare for working families';

const authorities = [
    { name: 'Telford', organisation: /^Telford and Wrekin Council$/i, login: () => cy.loginLocalAuthorityUser() },
    { name: 'Manchester', organisation: /^Manchester City Council$/i, login: () => cy.loginManchesterLA() },
];

const menus = [
    { link: 'Run a check', path: '/Home/MenuSingleCheck', destination: '/WorkingFamiliesCheck/Enter_Details_WF' },
    { link: 'Run a batch check', path: '/Home/MenuBulkCheck', destination: '/BulkCheck/Bulk_Check' },
];

for (const authority of authorities) {
    describe(`Eligibility menus for ${authority.name}`, () => {
        for (const menu of menus) {
            it(`shows all three options in order and starts Working Families from "${menu.link}"`, () => {
                authority.login();
                cy.visit('/home');
                cy.get('main .govuk-caption-l').invoke('text').should('match', authority.organisation);
                cy.get('main').contains('a', menu.link).click();
                cy.location('pathname').should('eq', menu.path);

                cy.get('.dfe-grid-container .dfe-card button').should(($buttons) => {
                    const labels = Array.from($buttons, (button) => button.textContent?.trim());
                    expect(labels).to.deep.equal([
                        workingFamilies,
                        'Early learning for 2-year-olds',
                        'Early years pupil premium',
                    ]);
                });

                cy.get('main').contains('button', workingFamilies).click();
                cy.location('pathname').should('eq', menu.destination);
                cy.get('main .govuk-caption-l').should('have.text', workingFamilies);
            });
        }
    });
}
